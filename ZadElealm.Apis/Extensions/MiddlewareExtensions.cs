using Microsoft.EntityFrameworkCore;
using ZadElealm.Apis.Middlewares;
using ZadElealm.Core.Errors;
using ZadElealm.Repository.Data.Datbases;
using ZadElealm.Repository.Data.SeedData;
using Serilog;

public static class MiddlewareExtensions
{
    // Decided by the folder the path really leads to. Extra slashes, backslashes, dots and Windows' own
    // spellings of a folder name all reach the same files.
    private static bool IsLegacyCertificatePath(IWebHostEnvironment environment, PathString path)
    {
        if (string.IsNullOrEmpty(environment.WebRootPath) || string.IsNullOrEmpty(path.Value) || path.Value.Contains('\0'))
            return false;

        var target = Path.GetFullPath(Path.Combine(environment.WebRootPath, path.Value.TrimStart('/', '\\')));
        var folder = Path.GetRelativePath(environment.WebRootPath, target).Split('/', '\\', ':')[0].TrimEnd('.', ' ');
        return folder.Equals("certificates", StringComparison.OrdinalIgnoreCase) || folder.Contains('~');
    }

    public static async Task ConfigureMiddlewareAsync(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        app.UseExceptionHandler();
        // Before the limiter: a refusal without the CORS header reaches the student as a connection error.
        app.UseCors("AllowSpecificOrigin");
        app.UseMiddleware<RateLimitingMiddleware>();
       //app.UseMiddleware<CsrfJwtMiddleware>();
        app.UseStatusCodePages(status => status.HttpContext.Response.WriteAsJsonAsync(
            new ApiResponse(status.HttpContext.Response.StatusCode)));
        app.Use(async (context, next) =>
        {
            if (IsLegacyCertificatePath(app.Environment, context.Request.Path))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next();
        });
        app.UseStaticFiles();
        app.UseHttpsRedirection();
        app.UseMiddleware<SwaggerBasicAuthMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();

        #region Update the database automatically
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<Program>>();

        try
        {
            var appDbContext = services.GetRequiredService<AppDbContext>();
            if (app.Environment.IsEnvironment("Testing"))
            {
                await appDbContext.Database.EnsureCreatedAsync().ConfigureAwait(false);
                logger.LogInformation("Integration-test database created successfully.");
            }
            else
            {
                await appDbContext.Database.MigrateAsync().ConfigureAwait(false);
                await AppDbContextSeed.SeedAsync(appDbContext, logger).ConfigureAwait(false);
                logger.LogInformation("AppDbContext migrated and seeded successfully.");
            }

        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"An error occurred while applying migrations: {ex.Message}");
        }
        #endregion
        app.MapControllers();
    }
}
