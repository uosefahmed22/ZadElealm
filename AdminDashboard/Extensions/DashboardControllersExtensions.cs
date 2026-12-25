using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace Microsoft.Extensions.DependencyInjection;

public static class DashboardControllersExtensions
{
    private const string ApiAssembly = "ZadElealm.Apis";

    /// <summary>
    /// Referencing the API project makes MVC serve its endpoints from this site too, where most of their
    /// services do not exist. The student API has its own site, so the dashboard serves only its own pages.
    /// </summary>
    public static IMvcBuilder ServeOnlyDashboardControllers(this IMvcBuilder builder)
        => builder.ConfigureApplicationPartManager(manager =>
        {
            foreach (var part in manager.ApplicationParts.Where(part => part.Name == ApiAssembly).ToList())
                manager.ApplicationParts.Remove(part);
        });
}
