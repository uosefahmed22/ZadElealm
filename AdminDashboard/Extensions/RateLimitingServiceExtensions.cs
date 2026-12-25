using AdminDashboard.Options;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace AdminDashboard.Extensions;

public static class RateLimitingServiceExtensions
{
    public static IServiceCollection AddRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitingOptions>(configuration.GetSection(RateLimitingOptions.SectionName));

        services.AddRateLimiter(options => options.RejectionStatusCode = StatusCodes.Status429TooManyRequests);
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((options, settings) =>
                options.AddFixedWindowLimiter("admin-login", limiter =>
                {
                    limiter.PermitLimit = settings.Value.LoginPermitLimit;
                    limiter.Window = TimeSpan.FromMinutes(settings.Value.LoginWindowMinutes);
                    limiter.QueueLimit = 0;
                    limiter.AutoReplenishment = true;
                }));

        return services;
    }
}
