using CloudinaryDotNet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using QuestPDF.Infrastructure;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json.Serialization;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Helpers;
using ZadElealm.Apis.Localization;
using ZadElealm.Apis.Middlewares;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Options;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Repository.Data.Datbases;
using ZadElealm.Repository.Repositories;
using ZadElealm.Service.AppServices;
using ZadElealm.Service.IdentityService;
using ZadElealm.Service.Documents;

namespace ZadElealm.Apis.Extensions
{
    public static class ApplicationServiceExtensions
    {
        public static IServiceCollection ConfigureApplicationServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddControllers(ArabicValidationMessages.Use)
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                    // An unreadable body then arrives without a text, and gets an Arabic one below.
                    options.AllowInputFormatterExceptionMessages = false;
                });
            // Add Swagger/OpenAPI support
            services.AddProblemDetails();
            // Add global exception handling middleware
            services.AddExceptionHandler<GlobalExceptionHandler>();

            QuestPDF.Settings.License = LicenseType.Community;

            ConfigureAuthentication(services, configuration);
            ConfigureDatabase(services, configuration);
            ConfigureCors(services, configuration);
            ConfigureDependencyInjection(services, configuration);
            ConfigureValidationErrorHandling(services);

            return services;
        }

        private static void ConfigureAuthentication(IServiceCollection services, IConfiguration configuration)
        {
            services.AddIdentity<AppUser, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedAccount = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireDigit = false;
                options.Password.RequiredLength = 8;
            }).AddEntityFrameworkStores<AppDbContext>()
                .AddSignInManager<SignInManager<AppUser>>()
                .AddErrorDescriber<ArabicIdentityErrorDescriber>()
                .AddDefaultTokenProviders();

            services.AddOptions<JwtOptions>()
                .Bind(configuration.GetSection(JwtOptions.SectionName))
                .Validate(
                    options => options.AccessTokenExpirationInMinutes > 0,
                    "Jwt:AccessTokenExpirationInMinutes must be a positive number.");
            var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidAudience = jwtOptions.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key))
            };

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = tokenValidationParameters;
            });

            services.AddSingleton(tokenValidationParameters);
        }

        private static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlServer(SqlServerConnectionString.WithoutMultipleActiveResultSets(
                    configuration.GetConnectionString("DefaultConnection")));
            });
        }

        private static void ConfigureCors(IServiceCollection services, IConfiguration configuration)
        {
            var allowedOrigins = configuration.GetSection("CorsSettings:AllowedOrigins").Get<string[]>()
                ?? new[] { "https://zad-elealm.netlify.app", "https://zadelealm-zadelealmangular.vercel.app" };

            services.AddCors(options =>
            {
                options.AddPolicy("AllowSpecificOrigin",
                    builder =>
                    {
                        builder
                            .WithOrigins(allowedOrigins)
                            .AllowAnyMethod()
                            .AllowAnyHeader();
                    });
            });
        }

        private static void ConfigureDependencyInjection(IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IEnrollmentReadRepository, EnrollmentReadRepository>();
            services.AddScoped<IEnrollmentWriteRepository, EnrollmentWriteRepository>();
            services.AddScoped<IRatingReadRepository, RatingReadRepository>();
            services.AddScoped<IUserRankReadRepository, UserRankReadRepository>();
            services.AddScoped<IVideoProgressReadRepository, VideoProgressReadRepository>();
            services.AddScoped<IAchievementRepository, AchievementRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IOtpService, OtpService>();
            services.AddScoped<IImageService, ImageService>();
            services.AddSingleton<ISendEmailService, SendEmailService>();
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
            services.AddScoped<IQuizService, QuizService>();
            services.AddScoped<IAssessmentService, AssessmentService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IVideoProgressService, VideoProgressService>();
            services.AddScoped<ICheckPasswordService, CheckPasswordService>();
            services.AddScoped<IUserRankCalculator, UserRankCalculator>();
            services.AddScoped<IAchievementService, AchievementService>();
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<CurrentUserProvider>();

            services.Configure<AppUrlOptions>(configuration);
            services.AddSingleton<ConfirmationLinkFactory>();
            services.AddScoped<ConfirmationEmailSender>();
            services.AddScoped<StudentAccountCreator>();
            services.AddScoped<PasswordResetPermission>();
            services.AddScoped<IClosedAccountLookup, ClosedAccountLookup>();
            services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));

            services.Configure<SwaggerAccessOptions>(configuration.GetSection(SwaggerAccessOptions.SectionName));

            services.Configure<RateLimitOptions>(configuration.GetSection("RateLimit"));
            services.AddMemoryCache();
            services.AddHybridCache();
            services.AddSingleton<ConcurrentDictionary<string, ClientStatistics>>();
            services.AddHostedService<RateLimitCleanupService>();

            var cloudinaryOptions = configuration.GetSection(CloudinaryOptions.SectionName).Get<CloudinaryOptions>()
                ?? new CloudinaryOptions();
            services.AddSingleton(new Cloudinary(new Account(
                cloudinaryOptions.CloudName,
                cloudinaryOptions.ApiKey,
                cloudinaryOptions.ApiSecret)));

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(typeof(ApplicationServiceExtensions).Assembly));
        }

        private static void ConfigureValidationErrorHandling(IServiceCollection services)
        {
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    // A missing or unreadable body is also reported under the parameter's name in the code,
                    // which means nothing to the reader.
                    var bodyParameters = context.ActionDescriptor.Parameters
                        .Where(parameter => parameter.BindingInfo?.BindingSource == BindingSource.Body)
                        .Select(parameter => parameter.Name)
                        .ToHashSet();
                    var errors = context.ModelState
                        .Where(entry => !bodyParameters.Contains(entry.Key))
                        .SelectMany(entry => entry.Value!.Errors)
                        .Select(error => string.IsNullOrEmpty(error.ErrorMessage)
                            ? "صيغة البيانات المرسلة غير صحيحة"
                            : error.ErrorMessage)
                        .ToArray();

                    var errorResponse = new ApiValidationErrorResponse
                    {
                        Errors = errors
                    };

                    return new BadRequestObjectResult(errorResponse);
                };
            });
        }
    }
}
