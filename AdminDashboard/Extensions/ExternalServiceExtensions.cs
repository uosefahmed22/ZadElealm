using AdminDashboard.Options;
using AdminDashboard.Services.QuizWriting;
using AdminDashboard.Services.YouTube;
using CloudinaryDotNet;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;
using ZadElealm.Service.AppServices;

namespace AdminDashboard.Extensions;

public static class ExternalServiceExtensions
{
    /// <summary>Systems outside the platform: YouTube, AI, image storage and email.</summary>
    public static IServiceCollection AddExternalServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient();
        services.Configure<YouTubeOptions>(configuration.GetSection(YouTubeOptions.SectionName));
        services.AddHttpClient<IYouTubePlaylistClient, YouTubePlaylistClient>();
        services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));
        services.AddHttpClient<IQuizWriter, GeminiQuizWriter>();

        // Built here rather than on first use, so a missing cloud name still stops the app at startup.
        var cloudinary = configuration.GetSection(CloudinaryOptions.SectionName).Get<CloudinaryOptions>() ?? new CloudinaryOptions();
        services.AddSingleton(new Cloudinary(new Account(cloudinary.CloudName, cloudinary.ApiKey, cloudinary.ApiSecret)));
        services.AddScoped<IImageService, ImageService>();

        services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));
        services.AddSingleton<ISendEmailService, SendEmailService>();

        return services;
    }
}
