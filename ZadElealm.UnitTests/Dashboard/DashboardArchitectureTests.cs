using AdminDashboard.Controllers;
using Xunit;

namespace ZadElealm.UnitTests.Dashboard;

/// <summary>Keeps the rules every dashboard feature follows. See AdminDashboard/README.md.</summary>
public sealed class DashboardArchitectureTests
{
    // The project reference stays because it hosts the API endpoints; the dashboard code must not lean on its types.
    [Fact]
    public void Dashboard_DoesNotUseApiProjectTypes()
        => Assert.DoesNotContain(
            typeof(HomeController).Assembly.GetReferencedAssemblies(),
            assembly => assembly.Name == "ZadElealm.Apis");
}
