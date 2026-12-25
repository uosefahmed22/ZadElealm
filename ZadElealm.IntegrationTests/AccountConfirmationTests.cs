using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.IntegrationTests;

public sealed class AccountConfirmationTests : IClassFixture<ZadElealmApiFactory>
{
    private const string Password = "Registration123!";
    private readonly RecordingEmailService _emails = new();
    private readonly WebApplicationFactory<Program> _factory;

    public AccountConfirmationTests(ZadElealmApiFactory factory)
    {
        _factory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISendEmailService>();
            services.AddSingleton<ISendEmailService>(_emails);
        }));
    }

    [Fact]
    public async Task Register_SendsALinkThatConfirmsTheAccountOnce()
    {
        using var client = CreateClient();
        var email = NewEmail();

        var register = await RegisterAsync(client, email);

        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        Assert.Equal(
            "تم إنشاء الحساب بنجاح. يرجى التحقق من بريدك الإلكتروني لتأكيد الحساب",
            await ReadMessageAsync(register));
        Assert.Equal("تأكيد البريد الإلكتروني", _emails.LastTo(email).Subject);
        var link = ExtractLink(_emails.LastTo(email).Body);
        Assert.StartsWith("https://zadelealm.runasp.net/api/Account/confirm-email?userId=", link);

        await AssertLinkConfirmsOnceAsync(client, link);
    }

    [Fact]
    public async Task ResentLink_ConfirmsTheAccount()
    {
        using var client = CreateClient();
        var email = NewEmail();
        await RegisterAsync(client, email);
        var firstBody = _emails.LastTo(email).Body;

        var resend = await client.PostAsync(
            $"/api/Account/resend-confirmation-email?email={Uri.EscapeDataString(email)}", null);

        Assert.Equal(HttpStatusCode.OK, resend.StatusCode);
        Assert.Equal("تأكيد البريد الإلكتروني", _emails.LastTo(email).Subject);
        Assert.NotEqual(firstBody, _emails.LastTo(email).Body);
        await AssertLinkConfirmsOnceAsync(client, ExtractLink(_emails.LastTo(email).Body));
    }

    [Fact]
    public async Task Register_WhenTheEmailCannotBeSent_RemovesTheAccount()
    {
        using var client = CreateClient();
        var email = NewEmail();
        _emails.FailFor(email);

        var register = await RegisterAsync(client, email);

        Assert.Equal(HttpStatusCode.InternalServerError, register.StatusCode);
        Assert.Equal("فشل في إرسال البريد الإلكتروني للتأكيد", await ReadMessageAsync(register));
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        Assert.Null(await userManager.FindByEmailAsync(email));
    }

    [Fact]
    public async Task Register_WithAnExistingEmail_IsRejected()
    {
        using var client = CreateClient();
        var email = NewEmail();
        await RegisterAsync(client, email);

        var second = await RegisterAsync(client, email);

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal("المستخدم موجود بالفعل", await ReadMessageAsync(second));
    }

    private static async Task AssertLinkConfirmsOnceAsync(HttpClient client, string link)
    {
        var path = new Uri(link).PathAndQuery;

        var confirm = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, confirm.StatusCode);
        Assert.Equal("https://zadelealm-zadelealmangular.vercel.app/login", confirm.Headers.Location?.ToString());

        var repeated = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.BadRequest, repeated.StatusCode);
        Assert.Equal("البريد الإلكتروني مؤكد بالفعل", await ReadMessageAsync(repeated));
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email)
        => client.PostAsJsonAsync("/api/Account/register", new
        {
            displayName = "طالب جديد",
            email,
            password = Password
        });

    private static string ExtractLink(string body)
        => WebUtility.HtmlDecode(Regex.Match(body, "href=\"([^\"]*confirm-email[^\"]*)\"").Groups[1].Value);

    private static string NewEmail() => $"confirm-{Guid.NewGuid():N}@test.com";

    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("message").GetString();
    }

    private HttpClient CreateClient()
        => _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

    private sealed class RecordingEmailService : ISendEmailService
    {
        private readonly ConcurrentQueue<EmailMessage> _sent = new();
        private readonly ConcurrentDictionary<string, byte> _failing = new();

        public void FailFor(string email) => _failing[email] = 0;

        public EmailMessage LastTo(string email) => _sent.Last(message => message.To == email);

        public Task<ApiDataResponse> SendEmailAsync(
            EmailMessage emailMessage,
            CancellationToken cancellationToken = default)
        {
            _sent.Enqueue(emailMessage);
            return Task.FromResult(new ApiDataResponse(_failing.ContainsKey(emailMessage.To) ? 503 : 200));
        }
    }
}
