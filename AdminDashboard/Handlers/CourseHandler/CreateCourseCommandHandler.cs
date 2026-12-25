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

        public CreateCourseCommandHandler(IUnitOfWork unitOfWork, IYouTubePlaylistClient youTube)
        {
            _unitOfWork = unitOfWork;
            _youTube = youTube;
        }

        public async Task<ApiDataResponse> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var form = request.playlistViewModel;

                var playlistId = YouTubePlaylistUrl.GetPlaylistId(form.PlaylistUrl);
                if (string.IsNullOrEmpty(playlistId))
                    return new ApiDataResponse(400, "Invalid playlist URL format");

                var category = await _unitOfWork.Repository<Category>().GetEntityAsync(form.CategoryId);
                if (category == null)
                    return new ApiDataResponse(404, "Category not found");

                var playlist = await _youTube.GetPlaylistAsync(playlistId);
                if (playlist == null)
                    return new ApiDataResponse(404, "Failed to retrieve playlist details from YouTube");

                var course = CreateCourse(playlist, form);

                var videos = await _youTube.GetVideosAsync(playlistId);
                if (!videos.Any())
                    return new ApiDataResponse(404, "No videos found in the playlist");

                course.Videos = videos.Select(video => CreateVideo(video, course)).ToList();
                course.CourseVideosCount = videos.Count;

                await _unitOfWork.Repository<Course>().AddAsync(course);
                var result = await _unitOfWork.Complete();

                return result > 0
                    ? new ApiDataResponse(200, course, "Course created successfully")
                    : new ApiDataResponse(500, "Failed to save the course");
            }
            catch (Exception)
            {
                return new ApiDataResponse(500, "An error occurred while creating the course");
            }
        }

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
