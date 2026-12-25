using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;
using ZadElealm.Apis.Helpers;
using ZadElealm.Apis.Middlewares;

namespace ZadElealm.UnitTests.Middleware;

public sealed class SwaggerBasicAuthMiddlewareTests
{
    [Theory]
    [InlineData("Development", null, true)]
    [InlineData("Development", "configured", false)]
    [InlineData("Production", null, false)]
    [InlineData("Staging", null, false)]
    public async Task WithoutALogin_OnlyAnUnconfiguredDeveloperMachineIsOpen(
        string environment, string? credential, bool expectedOpen)
    {
        var opened = false;
        var middleware = new SwaggerBasicAuthMiddleware(
            _ => { opened = true; return Task.CompletedTask; },
            Options.Create(new SwaggerAccessOptions { Username = credential, Password = credential }),
            Mock.Of<IHostEnvironment>(host => host.EnvironmentName == environment));
        var context = new DefaultHttpContext();
        context.Request.Path = "/swagger/index.html";

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedOpen, opened);
        Assert.Equal(expectedOpen ? 200 : 401, context.Response.StatusCode);
    }
}
