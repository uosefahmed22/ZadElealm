using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ZadElealm.Service.AppServices;
using ZadElealm.Service.IdentityService;

namespace ZadElealm.IntegrationTests;

/// <summary>
/// A missing registration only shows when the application starts or a page is opened. The host
/// validates every registration here; the real services the test factory replaces are built by hand.
/// </summary>
public sealed class ServiceCompositionTests : IClassFixture<ZadElealmApiFactory>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ServiceCompositionTests(ZadElealmApiFactory factory)
    {
        _factory = factory.WithWebHostBuilder(builder => builder.UseDefaultServiceProvider(options =>
        {
            options.ValidateOnBuild = true;
            options.ValidateScopes = true;
        }));
    }

    [Theory]
    [InlineData(typeof(CertificateService))]
    [InlineData(typeof(ImageService))]
    [InlineData(typeof(OtpService))]
    [InlineData(typeof(SendEmailService))]
    public async Task EveryServiceCanBeConstructed(Type replacedService)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        Assert.NotNull(ActivatorUtilities.CreateInstance(scope.ServiceProvider, replacedService));
    }
}
