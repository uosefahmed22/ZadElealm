using AdminDashboard.Options;
using AdminDashboard.Services;
using ZadElealm.Core.Service;
using ZadElealm.Service.AppServices;

namespace AdminDashboard.Extensions;

public static class FeatureServiceExtensions
{
    /// <summary>The dashboard's own handlers, settings and services.</summary>
    public static IServiceCollection AddDashboardFeatures(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AdminSettings>(configuration.GetSection(AdminSettings.SectionName));
        services.Configure<AdminBootstrapOptions>(configuration.GetSection(AdminBootstrapOptions.SectionName));
        services.AddScoped<PrimaryAdminSeeder>();
        services.AddScoped<PrimaryAdminPolicy>();
        services.AddScoped<AdminLimit>();
        services.AddScoped<AdminSignInService>();
        services.AddScoped<IQuizService, QuizService>();
        services.AddMediatR(options => options.RegisterServicesFromAssemblyContaining<PrimaryAdminPolicy>());

        return services;
    }
}
