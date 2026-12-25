using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using ZadElealm.Apis.Helpers;
using ZadElealm.Apis.Middlewares;

namespace ZadElealm.IntegrationTests;

public sealed class RateLimitCleanupTests : IClassFixture<ZadElealmApiFactory>
{
    private readonly ZadElealmApiFactory _factory;

    public RateLimitCleanupTests(ZadElealmApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task TheCleanupWatchesTheSameClientsTheLimiterCounts()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.UserAgent.ParseAdd("rate-limit-cleanup-test");

        await client.GetAsync("/api/Category");
        await client.GetAsync("/api/Category");

        var clients = _factory.Services.GetRequiredService<ConcurrentDictionary<string, ClientStatistics>>();
        var counted = Assert.Single(clients, entry => entry.Key.EndsWith("rate-limit-cleanup-test"));
        Assert.Equal(2, counted.Value.RequestCount);
    }

    [Fact]
    public async Task Cleanup_RemovesOnlyClientsThatWentQuiet()
    {
        var clients = new ConcurrentDictionary<string, ClientStatistics>
        {
            ["quiet"] = new() { LastRequestTime = DateTime.UtcNow.AddMinutes(-10), RequestCount = 1 },
            ["active"] = new() { LastRequestTime = DateTime.UtcNow, RequestCount = 1 }
        };
        using var cleanup = new RateLimitCleanupService(
            clients,
            Options.Create(new RateLimitOptions { MaxRequests = 10, TimeWindowMinutes = 1 }),
            NullLogger<RateLimitCleanupService>.Instance);

        await cleanup.StartAsync(CancellationToken.None);
        await cleanup.StopAsync(CancellationToken.None);

        Assert.Equal("active", Assert.Single(clients).Key);
    }
}
