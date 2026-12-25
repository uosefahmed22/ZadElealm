using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;
using ZadElealm.Repository.Data.Datbases;
using ZadElealm.Service.IdentityService;

namespace ZadElealm.IntegrationTests;

/// <summary>Runs the account flows with the real one-time code service instead of the fixed test code.</summary>
public sealed class AccountSecurityTests : IClassFixture<ZadElealmApiFactory>
{
    private const string Password = "OldPassword123!";
    private const string NewPassword = "NewPassword123!";
    private readonly CodeRecorder _codes = new();
    private readonly WebApplicationFactory<Program> _factory;

    public AccountSecurityTests(ZadElealmApiFactory factory)
    {
        _factory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOtpService>();
            services.AddScoped<OtpService>();
            services.AddSingleton(_codes);
            services.AddScoped<IOtpService, RecordingOtpService>();
        }));
    }

    [Fact]
    public async Task ForgottenPassword_IsResetOnceAfterTheCodeIsVerified()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/Account/forget-password?email={email}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetPasswordAsync(client, email, NewPassword)).StatusCode);

        var resetToken = await VerifyCodeAsync(client, email);

        Assert.Equal(HttpStatusCode.OK, (await ResetPasswordAsync(client, email, NewPassword, resetToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, email, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetPasswordAsync(client, email, Password, resetToken)).StatusCode);
    }

    [Fact]
    public async Task AVerifiedCode_OpensTheResetOnlyForWhoeverTypedIt()
    {
        using var owner = CreateClient(_factory);
        using var stranger = CreateClient(_factory);
        var email = await CreateStudentAsync();
        await owner.PostAsync($"/api/Account/forget-password?email={email}", null);
        var resetToken = await VerifyCodeAsync(owner, email);

        Assert.Equal(HttpStatusCode.BadRequest, (await ResetPasswordAsync(stranger, email, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetPasswordAsync(stranger, email, NewPassword, "guess")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await ResetPasswordAsync(owner, email, NewPassword, resetToken)).StatusCode);
    }

    [Fact]
    public async Task ACode_StopsWorkingAfterTooManyWrongGuesses()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        await client.PostAsync($"/api/Account/forget-password?email={email}", null);
        var code = _codes.Last(email);
        var wrong = code == "000000" ? "000001" : "000000";
        for (var guess = 0; guess < 5; guess++)
            await client.PostAsync($"/api/Account/verify-otp?email={email}&otp={wrong}", null);

        var response = await client.PostAsync($"/api/Account/verify-otp?email={email}&otp={code}", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task TheReset_IgnoresTheLetterCaseOfTheEmail()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        await client.PostAsync($"/api/Account/forget-password?email={email.ToUpperInvariant()}", null);

        var resetToken = await VerifyCodeAsync(client, email, _codes.Last(email.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.OK, (await ResetPasswordAsync(client, email, NewPassword, resetToken)).StatusCode);
    }

    [Fact]
    public async Task ResettingThePassword_EndsEveryOpenSession()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        var session = await ReadSessionAsync(await LoginAsync(client, email, Password));
        await client.PostAsync($"/api/Account/forget-password?email={email}", null);
        var resetToken = await VerifyCodeAsync(client, email);
        Assert.Equal(HttpStatusCode.OK, (await ResetPasswordAsync(client, email, NewPassword, resetToken)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, session)).StatusCode);
    }

    [Fact]
    public async Task ChangingThePassword_EndsTheOtherSessionsAndKeepsThisOne()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        var otherDevice = await ReadSessionAsync(await LoginAsync(client, email, Password));
        var thisDevice = await ReadSessionAsync(await LoginAsync(client, email, Password));
        SignIn(client, thisDevice.Token);

        var change = await client.PostAsJsonAsync(
            "/api/Account/change-password",
            new { currentPassword = Password, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, otherDevice)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(client, thisDevice)).StatusCode);
    }

    [Fact]
    public async Task ClosingTheAccount_EndsItsSessions()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        SignIn(client, (await ReadSessionAsync(await LoginAsync(client, email, Password))).Token);

        Assert.Equal(HttpStatusCode.OK, (await DeleteAccountAsync(client, Password)).StatusCode);

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await dbContext.Users.IgnoreQueryFilters().SingleAsync(candidate => candidate.Email == email);
        Assert.NotNull(user.DeletedAt);
        Assert.True(await dbContext.RefreshTokens.Where(token => token.UserId == user.Id).AllAsync(token => token.IsRevoked));
    }

    [Fact]
    public async Task ATokenIssuedBeforeAnEmailChange_NeverActsOnTheNextOwnerOfThatEmail()
    {
        using var client = CreateClient(_factory);
        var oldEmail = await CreateStudentAsync();
        SignIn(client, (await ReadSessionAsync(await LoginAsync(client, oldEmail, Password))).Token);
        var newEmail = NewEmail();
        await client.PostAsJsonAsync("/api/Account/send-email-otp", new { newEmail, password = Password });
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            "/api/Account/update-email",
            new { newEmail, token = _codes.Last(newEmail) })).StatusCode);
        await CreateStudentAsync(email: oldEmail);

        await client.PostAsJsonAsync("/api/Account/update-profile", new { displayName = "اسم جديد" });

        Assert.Equal("طالب الأمان", await ReadDisplayNameAsync(oldEmail));
        Assert.Equal("اسم جديد", await ReadDisplayNameAsync(newEmail));
    }

    [Fact]
    public async Task AnEmailTakenWhileTheCodeWasOnItsWay_IsRefused()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        SignIn(client, (await ReadSessionAsync(await LoginAsync(client, email, Password))).Token);
        var newEmail = NewEmail();
        await client.PostAsJsonAsync("/api/Account/send-email-otp", new { newEmail, password = Password });
        await CreateStudentAsync(email: newEmail);

        var update = await client.PostAsJsonAsync(
            "/api/Account/update-email",
            new { newEmail, token = _codes.Last(newEmail) });

        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task StudentsWithTheSameNameAtDifferentProviders_CanBothRegister()
    {
        using var client = CreateClient(_factory);
        var name = $"ahmed{Guid.NewGuid():N}";

        Assert.Equal(HttpStatusCode.OK, (await RegisterAsync(client, $"{name}@gmail.test")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RegisterAsync(client, $"{name}@yahoo.test")).StatusCode);
    }

    [Fact]
    public async Task RegisteringWithTheEmailOfAClosedAccount_SaysSo()
    {
        using var client = CreateClient(_factory);
        var email = NewEmail();
        await RegisterAsync(client, email);
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await userManager.FindByEmailAsync(email);
            user!.IsDeleted = true;
            await userManager.UpdateAsync(user);
        }

        var response = await RegisterAsync(client, email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("حساب مغلق", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task SigningIn_PausesAfterRepeatedWrongPasswords()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        for (var attempt = 0; attempt < 5; attempt++)
            await LoginAsync(client, email, "WrongPassword1!");

        var response = await LoginAsync(client, email, Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        // The student app reads this word as "confirm your email first".
        Assert.DoesNotContain("تأكيد", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task AskingForEmailChangeCodes_IsLimited()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        SignIn(client, (await ReadSessionAsync(await LoginAsync(client, email, Password))).Token);

        var first = await client.PostAsJsonAsync("/api/Account/send-email-otp", new { newEmail = NewEmail(), password = Password });
        var second = await client.PostAsJsonAsync("/api/Account/send-email-otp", new { newEmail = NewEmail(), password = Password });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task ACode_WorksOnlyOnce()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        await client.PostAsync($"/api/Account/forget-password?email={email}", null);
        var url = $"/api/Account/verify-otp?email={email}&otp={_codes.Last(email)}";

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(url, null)).StatusCode);
    }

    [Fact]
    public async Task ChangingTheEmail_DoesNotOpenAPasswordReset()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        var newEmail = NewEmail();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await ReadTokenAsync(await LoginAsync(client, email, Password)));
        await client.PostAsJsonAsync("/api/Account/send-email-otp", new { newEmail, password = Password });
        var update = await client.PostAsJsonAsync(
            "/api/Account/update-email",
            new { newEmail, token = _codes.Last(newEmail) });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        using var stranger = CreateClient(_factory);
        var reset = await ResetPasswordAsync(stranger, newEmail, NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(stranger, newEmail, Password)).StatusCode);
    }

    [Theory]
    [InlineData("not-base64!")]
    [InlineData("abc")]
    [InlineData("bm90LWEtcmVhbC10b2tlbg==")]
    public async Task DamagedConfirmationLink_IsRefusedWithAClearMessage(string token)
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync(confirmed: false);
        using var scope = _factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(email);

        var response = await client.GetAsync(
            $"/api/Account/confirm-email?userId={user!.Id}&token={Uri.EscapeDataString(token)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "فشل في تأكيد البريد الإلكتروني. الرمز غير صالح أو منتهي الصلاحية",
            body.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ASigningKeyOutsideAscii_IssuesTokensTheApiAccepts()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting(
            "Jwt:Key",
            "مفتاح-اختبار-طويل-بما-يكفي-للتوقيع-0123456789"));
        using var client = CreateClient(factory);
        var email = await CreateStudentAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await ReadTokenAsync(await LoginAsync(client, email, Password)));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/Account/get-User-Profile")).StatusCode);
    }

    [Fact]
    public async Task CurrentUser_DescribesTheCallerWithoutIssuingAnotherSession()
    {
        using var client = CreateClient(_factory);
        var email = await CreateStudentAsync();
        var token = await ReadTokenAsync(await LoginAsync(client, email, Password));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var sessionsBefore = await CountSessionsAsync(email);

        var response = await client.GetAsync("/api/Account/current-user");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        Assert.Equal(email, data.GetProperty("email").GetString());
        Assert.Equal("طالب الأمان", data.GetProperty("displayName").GetString());
        Assert.Equal(token, data.GetProperty("token").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("refreshToken").ValueKind);
        Assert.Equal(sessionsBefore, await CountSessionsAsync(email));
    }

    private async Task<int> CountSessionsAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userId = await dbContext.Users.Where(user => user.Email == email).Select(user => user.Id).SingleAsync();
        return await dbContext.RefreshTokens.CountAsync(token => token.UserId == userId);
    }

    private async Task<string> ReadDisplayNameAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users
            .Where(user => user.Email == email)
            .Select(user => user.DisplayName)
            .SingleAsync();
    }

    private async Task<string> VerifyCodeAsync(HttpClient client, string email, string? code = null)
    {
        var verify = await client.PostAsync(
            $"/api/Account/verify-otp?email={email}&otp={code ?? _codes.Last(email)}", null);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        using var body = JsonDocument.Parse(await verify.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("data").GetProperty("resetToken").GetString()!;
    }

    private static void SignIn(HttpClient client, string token)
        => client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email)
        => client.PostAsJsonAsync("/api/Account/register", new { displayName = "طالب", email, password = Password });

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, Session session)
        => client.PostAsJsonAsync("/api/Account/refresh-token", session);

    private static Task<HttpResponseMessage> DeleteAccountAsync(HttpClient client, string password)
        => client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/Account/delete-account")
        {
            Content = JsonContent.Create(new { password })
        });

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("message").GetString()!;
    }

    private static async Task<Session> ReadSessionAsync(HttpResponseMessage login)
    {
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var data = body.RootElement.GetProperty("data");
        return new Session(data.GetProperty("token").GetString()!, data.GetProperty("refreshToken").GetString()!);
    }

    private sealed record Session(string Token, string RefreshToken);

    private async Task<string> CreateStudentAsync(bool confirmed = true, string? email = null)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        email ??= NewEmail();
        var user = new AppUser
        {
            DisplayName = "طالب الأمان",
            Email = email,
            UserName = $"student-{Guid.NewGuid():N}",
            EmailConfirmed = confirmed
        };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, "User")).Succeeded);
        return email;
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
        => client.PostAsJsonAsync("/api/Account/login", new { email, password });

    private static Task<HttpResponseMessage> ResetPasswordAsync(
        HttpClient client, string email, string password, string? resetToken = null)
        => client.PostAsJsonAsync(
            "/api/Account/reset-password",
            new { email, resetToken, newPassword = password, confirmPassword = password });

    private static async Task<string> ReadTokenAsync(HttpResponseMessage login)
    {
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("data").GetProperty("token").GetString()!;
    }

    private static string NewEmail() => $"security-{Guid.NewGuid():N}@test.com";

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
        => factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

    private sealed class CodeRecorder
    {
        private readonly Dictionary<string, string> _codes = [];

        public string Last(string email) => _codes[email];

        public void Record(string email, string code) => _codes[email] = code;
    }

    private sealed class RecordingOtpService : IOtpService
    {
        private readonly OtpService _inner;
        private readonly CodeRecorder _codes;

        public RecordingOtpService(OtpService inner, CodeRecorder codes)
        {
            _inner = inner;
            _codes = codes;
        }

        public string GenerateOtp(string email)
        {
            var code = _inner.GenerateOtp(email);
            _codes.Record(email, code);
            return code;
        }

        public bool IsValidOtp(string email, string otp) => _inner.IsValidOtp(email, otp);
    }
}
