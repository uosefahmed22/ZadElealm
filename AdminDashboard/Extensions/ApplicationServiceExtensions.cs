namespace AdminDashboard.Extensions;

public static class ApplicationServiceExtensions
{
    /// <summary>Registers everything the dashboard needs. Each group lives in its own file.</summary>
    public static IServiceCollection ConfigureApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
        => services
            .AddDashboardAuthentication()
            .AddPersistence(configuration)
            .AddDashboardFeatures(configuration)
            .AddExternalServices(configuration)
            .AddHostedApiServices(configuration);
}
