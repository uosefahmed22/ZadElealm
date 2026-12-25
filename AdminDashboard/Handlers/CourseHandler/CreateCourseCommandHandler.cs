using AdminDashboard.Commands.CourseCommand;
using AdminDashboard.Models;
using AdminDashboard.Services.YouTube;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;

namespace AdminDashboard.Handlers.CourseHandler
{
    public class CreateCourseCommandHandler : IRequestHandler<CreateCourseCommand, ApiDataResponse>
    {
        private const string DefaultLanguage = "العربي";

        private readonly IUnitOfWork _unitOfWork;
        private readonly IYouTubePlaylistClient _youTube;
        private readonly ILogger<CreateCourseCommandHandler> _logger;

        public CreateCourseCommandHandler(
            IUnitOfWork unitOfWork,
            IYouTubePlaylistClient youTube,
            ILogger<CreateCourseCommandHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _youTube = youTube;
            _logger = logger;
        }

        public async Task<ApiDataResponse> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var form = request.playlistViewModel;

                var playlistId = YouTubePlaylistUrl.GetPlaylistId(form.PlaylistUrl);
                if (string.IsNullOrEmpty(playlistId))
                    return Failure(400, "رابط قائمة التشغيل غير صحيح.");

                var category = await _unitOfWork.Repository<Category>().GetEntityAsync(form.CategoryId);
                if (category == null)
                    return Failure(404, "التصنيف المختار غير موجود.");

                var playlist = await _youTube.GetPlaylistAsync(playlistId);
                if (playlist == null)
                    return Failure(404, "تعذر الحصول على بيانات قائمة التشغيل من يوتيوب.");

                var course = CreateCourse(playlist, form);

                var videos = await _youTube.GetVideosAsync(playlistId);
                if (videos == null)
                    return Failure(502, "تعذر قراءة كل دروس القائمة من يوتيوب، فلم يُحفظ الكورس. حاول مرة أخرى بعد قليل.");
                if (!videos.Any())
                    return Failure(404, "لا توجد فيديوهات في قائمة التشغيل.");

                course.Videos = videos.Select(video => CreateVideo(video, course)).ToList();
                course.CourseVideosCount = videos.Count;

                await _unitOfWork.Repository<Course>().AddAsync(course);
                var result = await _unitOfWork.Complete();

                return result > 0
                    ? new ApiDataResponse(200, course, $"تمت إضافة الكورس، وعدد دروسه {ZadElealm.Core.Localization.ArabicNumerals.Format(videos.Count)}.")
                    : Failure(500, "تعذر حفظ الكورس.");
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Creating a course from a playlist failed.");
                return Failure(500, "حدث خطأ أثناء إضافة الكورس. حاول مرة أخرى.");
            }
        }

        private static ApiDataResponse Failure(int statusCode, string message) => new(statusCode, null, message);

        private static Course CreateCourse(YouTubePlaylist playlist, PlaylistViewModel form) => new()
        {
            Name = playlist.Title,
            Description = playlist.Description ?? playlist.Title,
            Author = !string.IsNullOrEmpty(form.Author) ? form.Author : playlist.ChannelTitle,
            CourseLanguage = !string.IsNullOrEmpty(form.CourseLanguage) ? form.CourseLanguage : DefaultLanguage,
            CreatedAt = DateTime.Now,
            ImageUrl = playlist.ThumbnailUrl,
            CategoryId = form.CategoryId
        };

        // OrderInCourse is left unset on purpose: a real order turns on the lesson sequence lock for students.
        private static Video CreateVideo(YouTubeVideo video, Course course) => new()
        {
            Title = video.Title,
            Description = video.Description,
            VideoUrl = $"https://www.youtube.com/watch?v={video.Id}",
            ThumbnailUrl = video.ThumbnailUrl,
            VideoDuration = video.Duration,
            Course = course
        };
    }
}
