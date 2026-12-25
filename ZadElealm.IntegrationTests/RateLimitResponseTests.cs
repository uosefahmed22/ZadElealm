using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ZadElealm.IntegrationTests;

public sealed class RateLimitResponseTests : IClassFixture<ZadElealmApiFactory>
{
    private const string StudentSite = "http://localhost:4200";
    private readonly ZadElealmApiFactory _factory;

    public RateLimitResponseTests(ZadElealmApiFactory factory) => _factory = factory;

    // Without the header the browser hides the answer, and the student only sees a connection error.
    [Fact]
    public async Task TooManyRequests_IsReadableByTheStudentSite()
    {
        using var client = _factory
            .WithWebHostBuilder(builder => builder.UseSetting("RateLimit:MaxRequests", "1"))
            .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("Origin", StudentSite);

        await client.GetAsync("/api/Category");
        var response = await client.GetAsync("/api/Category");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(StudentSite, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }
}
