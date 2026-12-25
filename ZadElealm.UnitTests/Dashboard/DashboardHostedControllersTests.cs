using AdminDashboard.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class DashboardHostedControllersTests
{
    [Fact]
    public void Dashboard_ServesItsOwnControllersOnly()
    {
        var environment = Mock.Of<IWebHostEnvironment>(host => host.ApplicationName == "AdminDashboard");
        var services = new ServiceCollection().AddSingleton(environment);
        var mvc = services.AddControllersWithViews();
        Assert.Contains(HostedAssemblies(mvc), assembly => assembly == "ZadElealm.Apis");

        mvc.ServeOnlyDashboardControllers();

        Assert.Equal(typeof(HomeController).Assembly.GetName().Name, Assert.Single(HostedAssemblies(mvc)));
    }

    private static string?[] HostedAssemblies(IMvcBuilder mvc)
    {
        var controllers = new ControllerFeature();
        mvc.PartManager.PopulateFeature(controllers);
        return controllers.Controllers.Select(controller => controller.Assembly.GetName().Name).Distinct().ToArray();
    }
}
