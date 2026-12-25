using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ZadElealm.IntegrationTests;

/// <summary>The API documentation lists every endpoint, so it is only served to people who have its credentials.</summary>
public sealed class ApiDocumentationAccessTests : IClassFixture<ZadElealmApiFactory>
{
    private const string Username = "docs-reader";
    private const string Password = "docs:password";
    private readonly ZadElealmApiFactory _factory;

    public ApiDocumentationAccessTests(ZadElealmApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/swagger/v1/swagger.json")]
    [InlineData("/swagger/index.html")]
    [InlineData("/scalar")]
    [InlineData("/scalar/v1")]
    public async Task Documentation_AsksForCredentials(string path)
    {
        using var client = CreateClient(Username, Password);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Basic", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
    }

    [Theory]
    [InlineData("/swagger/v1/swagger.json")]
    [InlineData("/scalar/v1")]
    public async Task Documentation_OpensWithTheConfiguredCredentials(string path)
    {
        using var client = CreateClient(Username, Password);
        client.DefaultRequestHeaders.Authorization = Basic($"{Username}:{Password}");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("Basic not-base64!")]
    [InlineData("Basic bm9jb2xvbg==")]
    [InlineData("Basic ")]
    [InlineData("Basic")]
    [InlineData("Bearer something")]
    public async Task UnusableHeader_IsRefusedInsteadOfFailing(string header)
    {
        using var client = CreateClient(Username, Password);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", header);

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("docs-reader:wrong")]
    [InlineData("someone:docs:password")]
    public async Task WrongCredentials_AreRefused(string credentials)
    {
        using var client = CreateClient(Username, Password);
        client.DefaultRequestHeaders.Authorization = Basic(credentials);

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The committed settings leave both values empty, so an empty login must not count as a match.
    [Theory]
    [InlineData("", "")]
    [InlineData("docs-reader", "")]
    public async Task WithoutConfiguredCredentials_NobodyGetsIn(string username, string password)
    {
        using var client = CreateClient(username, password);
        client.DefaultRequestHeaders.Authorization = Basic($"{username}:{password}");

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OtherPages_DoNotAskForTheDocumentationCredentials()
    {
        using var client = CreateClient(Username, Password);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/Category")).StatusCode);
    }

    private static AuthenticationHeaderValue Basic(string credentials)
        => new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials)));

    private HttpClient CreateClient(string username, string password)
        => _factory
            .WithWebHostBuilder(builder => builder
                .UseSetting("SwaggerSettings:Username", username)
                .UseSetting("SwaggerSettings:Password", password))
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
}
