using AdminDashboard.Extensions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class DashboardServiceRegistrationTests
{
    // Several of these are used by no dashboard page, only by the API controllers this app hosts, so nothing
    // else would fail if one were dropped.
    [Theory]
    [InlineData(typeof(IUnitOfWork), ServiceLifetime.Scoped)]
    [InlineData(typeof(IImageService), ServiceLifetime.Scoped)]
    [InlineData(typeof(ISendEmailService), ServiceLifetime.Singleton)]
    [InlineData(typeof(IOtpService), ServiceLifetime.Scoped)]
    [InlineData(typeof(IQuizService), ServiceLifetime.Scoped)]
    [InlineData(typeof(INotificationService), ServiceLifetime.Scoped)]
    [InlineData(typeof(IVideoProgressService), ServiceLifetime.Scoped)]
    [InlineData(typeof(IVideoProgressReadRepository), ServiceLifetime.Scoped)]
    [InlineData(typeof(ICertificateService), ServiceLifetime.Scoped)]
    [InlineData(typeof(ICertificateFileStorage), ServiceLifetime.Singleton)]
    [InlineData(typeof(IMemoryCache), ServiceLifetime.Singleton)]
    public void SharedService_IsRegisteredOnceWithItsLifetime(Type service, ServiceLifetime lifetime)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=unused.invalid",
                ["CloudinarySetting:CloudName"] = "test"
            })
            .Build();

        var services = new ServiceCollection().ConfigureApplicationServices(configuration);

        Assert.Equal(lifetime, Assert.Single(services, descriptor => descriptor.ServiceType == service).Lifetime);
    }
}
