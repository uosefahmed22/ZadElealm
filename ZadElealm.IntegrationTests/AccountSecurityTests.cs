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

        var verify = await client.PostAsync($"/api/Account/verify-otp?email={email}&otp={_codes.Last(email)}", null);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await ResetPasswordAsync(client, email, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, email, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetPasswordAsync(client, email, Password)).StatusCode);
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

    private async Task<string> CreateStudentAsync(bool confirmed = true)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = NewEmail();
        var user = new AppUser
        {
            DisplayName = "طالب الأمان",
            Email = email,
            UserName = email,
            EmailConfirmed = confirmed
        };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, "User")).Succeeded);
        return email;
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
        => client.PostAsJsonAsync("/api/Account/login", new { email, password });

    private static Task<HttpResponseMessage> ResetPasswordAsync(HttpClient client, string email, string password)
        => client.PostAsJsonAsync(
            "/api/Account/reset-password",
            new { email, newPassword = password, confirmPassword = password });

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
