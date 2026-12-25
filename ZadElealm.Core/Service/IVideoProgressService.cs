using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;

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
