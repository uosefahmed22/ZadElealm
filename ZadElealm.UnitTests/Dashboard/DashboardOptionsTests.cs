using AdminDashboard.Extensions;
using AdminDashboard.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class DashboardOptionsTests
{
    [Fact]
    public void LoginRateLimit_UsesFiveAttemptsPerMinuteWhenNotConfigured()
    {
        var options = BuildRateLimitingOptions([]);

        Assert.Equal(5, options.LoginPermitLimit);
        Assert.Equal(1, options.LoginWindowMinutes);
    }

    [Fact]
    public void LoginRateLimit_ReadsTheRateLimitingSection()
    {
        var options = BuildRateLimitingOptions(new Dictionary<string, string?>
        {
            ["RateLimiting:LoginPermitLimit"] = "3",
            ["RateLimiting:LoginWindowMinutes"] = "7"
        });

        Assert.Equal(3, options.LoginPermitLimit);
        Assert.Equal(7, options.LoginWindowMinutes);
    }

    [Fact]
    public void AdminSettings_AllowTenRolesWhenNotConfigured()
        => Assert.Equal(10, new AdminSettings().MaxAdminCount);

    private static RateLimitingOptions BuildRateLimitingOptions(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        using var services = new ServiceCollection().AddRateLimiting(configuration).BuildServiceProvider();
        return services.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
    }
}
