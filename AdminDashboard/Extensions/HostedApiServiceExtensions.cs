using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Options;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Repository.Repositories;
using ZadElealm.Service.AppServices;
using ZadElealm.Service.Documents;
using ZadElealm.Service.IdentityService;

namespace AdminDashboard.Extensions;

public static class HostedApiServiceExtensions
{
    /// <summary>
    /// Services no dashboard page uses. Referencing ZadElealm.Apis also hosts its controllers in this app,
    /// so these stay until the owner decides whether the dashboard should keep serving them.
    /// </summary>
    public static IServiceCollection AddHostedApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<IQuizService, QuizService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IVideoProgressService, VideoProgressService>();
        services.AddScoped<IVideoProgressReadRepository, VideoProgressReadRepository>();

        services.AddCertificates(configuration);
        services.AddRestrictedCors(configuration);
        services.AddApiValidationErrors();

        return services;
    }

    private static void AddCertificates(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ICertificateService, CertificateService>();
        services.AddOptions<CertificateStorageOptions>()
            .Bind(configuration.GetSection(CertificateStorageOptions.SectionName))
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.PrivatePath) &&
                !string.IsNullOrWhiteSpace(options.LegacyPublicPath) &&
                !string.IsNullOrWhiteSpace(options.LogoPath),
                "Certificate storage paths are required.")
            .ValidateOnStart();
        services.AddSingleton<ICertificateFileStorage>(serviceProvider =>
            new CertificateFileStorage(
                serviceProvider.GetRequiredService<IHostEnvironment>().ContentRootPath,
                serviceProvider.GetRequiredService<IOptions<CertificateStorageOptions>>().Value));
    }

    private static void AddRestrictedCors(this IServiceCollection services, IConfiguration configuration)
        => services.AddCors(options =>
            options.AddPolicy("Restricted", builder =>
                builder.WithOrigins(configuration["FrontbaseUrl"]!)
                    .WithMethods("GET", "POST")
                    .WithHeaders("Content-Type", "Authorization")));

    private static void AddApiValidationErrors(this IServiceCollection services)
        => services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context =>
                new BadRequestObjectResult(new ApiValidationErrorResponse
                {
                    Errors = context.ModelState.Values
                        .SelectMany(entry => entry.Errors)
                        .Select(error => error.ErrorMessage)
                        .ToArray()
                }));
}
