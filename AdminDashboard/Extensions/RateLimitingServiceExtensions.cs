using System.Threading.RateLimiting;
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
                // Counted per address. One shared count would let any visitor keep every admin out.
                options.AddPolicy("admin-login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.Value.LoginPermitLimit,
                        Window = TimeSpan.FromMinutes(settings.Value.LoginWindowMinutes),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    })));

        return services;
    }
}
