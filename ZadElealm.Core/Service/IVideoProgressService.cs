using ZadElealm.Core.Errors;

namespace ZadElealm.Core.Service
{
    public interface IVideoProgressService
    {
        Task<ApiDataResponse> UpdateProgressAsync(string userId, int videoId, TimeSpan watchedDuration, CancellationToken cancellationToken = default);
        Task<ApiDataResponse> GetCourseProgressAsync(string userId, int courseId, CancellationToken cancellationToken = default);
        Task<bool> CheckCourseCompletionEligibilityAsync(string userId, int courseId, CancellationToken cancellationToken = default);
        Task<ApiDataResponse> GetVideoProgressAsync(string userId, int videoId, CancellationToken cancellationToken = default);
    }
}
