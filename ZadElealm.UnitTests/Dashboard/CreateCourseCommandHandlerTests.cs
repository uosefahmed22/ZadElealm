using System.Net;
using AdminDashboard.Commands.CourseCommand;
using AdminDashboard.Handlers.CourseHandler;
using AdminDashboard.Models;
using AdminDashboard.Options;
using AdminDashboard.Services.YouTube;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;
using ZadElealm.Core.Models;
using ZadElealm.Repository.Repositories;

namespace ZadElealm.UnitTests.Dashboard;

/// <summary>
/// Pins what a playlist import saves today. YouTube is always a stub: no test here touches the network.
/// </summary>
public sealed class CreateCourseCommandHandlerTests : DashboardTestBase
{
    private const string Api = "https://www.googleapis.com/youtube/v3/";
    private const string PlaylistUrl = "https://www.youtube.com/playlist?list=PL1";
    private const string PlaylistCall = Api + "playlists?part=snippet&id=PL1&key=test-key";
    private const string FirstPageCall = Api + "playlistItems?part=snippet&maxResults=50&playlistId=PL1&key=test-key&pageToken=";
    private const string SecondPageCall = FirstPageCall + "NEXT";

    private readonly StubYouTube _youTube = new();

    [Fact]
    public async Task Handle_SavesCourseAndVideosExactlyAsYouTubeReturnsThem()
    {
        await SeedCategoryAsync();
        _youTube.Json(PlaylistCall, """
            {"items":[{"snippet":{"title":"شرح الأربعين","description":"وصف القائمة","channelTitle":"قناة العلم",
            "thumbnails":{"high":{"url":"https://img/playlist.jpg"}}}}]}
            """);
        _youTube.Json(FirstPageCall, Page("NEXT", Item("v2"), Item("v1")));
        _youTube.Json(SecondPageCall, Page(null, Item("v3"), Item("upcoming")));
        _youTube.Json(DurationCall("v2"), Duration("PT1H2M3S"));
        _youTube.Json(DurationCall("v1"), Duration("PT45S"));
        _youTube.Json(DurationCall("v3"), Duration("PT5M"));
        _youTube.Json(DurationCall("upcoming"), Duration("P0D"));

        var startedAt = DateTime.Now;
        var response = await HandleAsync();

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("تمت إضافة الكورس، وعدد دروسه ٣.", response.Message);

        DbContext.ChangeTracker.Clear();
        var course = await DbContext.Courses.Include(item => item.Videos).SingleAsync();
        Assert.Equal("شرح الأربعين", course.Name);
        Assert.Equal("وصف القائمة", course.Description);
        Assert.Equal("قناة العلم", course.Author);
        Assert.Equal("العربي", course.CourseLanguage);
        Assert.Equal("https://img/playlist.jpg", course.ImageUrl);
        Assert.Equal(1, course.CategoryId);
        Assert.Equal(3, course.CourseVideosCount);
        Assert.Equal(0, course.rating);
        Assert.False(course.IsDeleted);
        Assert.InRange(course.CreatedAt, startedAt, DateTime.Now);

        // OrderInCourse stays 0: a real order would turn on the lesson sequence lock for enrolled students.
        Assert.Equal(
            [
                ("title v2", "description v2", "https://www.youtube.com/watch?v=v2", "https://img/v2.jpg", new TimeSpan(1, 2, 3), 0),
                ("title v1", "description v1", "https://www.youtube.com/watch?v=v1", "https://img/v1.jpg", TimeSpan.FromSeconds(45), 0),
                ("title v3", "description v3", "https://www.youtube.com/watch?v=v3", "https://img/v3.jpg", TimeSpan.FromMinutes(5), 0)
            ],
            course.Videos.OrderBy(video => video.Id).Select(video =>
                (video.Title, video.Description, video.VideoUrl, video.ThumbnailUrl, video.VideoDuration, video.OrderInCourse)));

        Assert.Equal(
            [PlaylistCall, FirstPageCall, DurationCall("v2"), DurationCall("v1"), SecondPageCall, DurationCall("v3"), DurationCall("upcoming")],
            _youTube.Calls);
    }

    [Fact]
    public async Task Handle_PrefersAuthorAndLanguageFromTheFormAndFallsBackToTitleForDescription()
    {
        await SeedCategoryAsync();
        _youTube.Json(PlaylistCall, """
            {"items":[{"snippet":{"title":"عنوان","channelTitle":"قناة","thumbnails":{"high":{"url":"https://img/p.jpg"}}}}]}
            """);
        _youTube.Json(FirstPageCall, Page(null, Item("v1")));
        _youTube.Json(DurationCall("v1"), Duration("PT1M"));

        await HandleAsync(author: "الشيخ", language: "English");

        var course = await DbContext.Courses.SingleAsync();
        Assert.Equal("عنوان", course.Description);
        Assert.Equal("الشيخ", course.Author);
        Assert.Equal("English", course.CourseLanguage);
    }

    [Fact]
    public async Task Handle_SkipsVideosThatHaveNoIdOrNoReadableDetails()
    {
        await SeedCategoryAsync();
        SetupPlaylist();
        _youTube.Json(FirstPageCall,
            Page(null, """{"snippet":{"title":"no id"}}""", """{"snippet":null}""", Item("private"), Item("down"), Item("badDuration"), Item("kept")));
        _youTube.Json(DurationCall("private"), """{"items":[]}""");
        _youTube.Status(DurationCall("down"), HttpStatusCode.NotFound);
        _youTube.Json(DurationCall("badDuration"), Duration("not-a-duration"));
        _youTube.Json(DurationCall("kept"), Duration("PT1M"));

        var response = await HandleAsync();

        Assert.Equal(200, response.StatusCode);
        var course = await DbContext.Courses.Include(item => item.Videos).SingleAsync();
        Assert.Equal(1, course.CourseVideosCount);
        Assert.Equal("title kept", Assert.Single(course.Videos).Title);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_WhenALaterPageFails_SavesNothing(bool throws)
    {
        await SeedCategoryAsync();
        SetupPlaylist();
        _youTube.Json(FirstPageCall, Page("NEXT", Item("v1")));
        _youTube.Json(DurationCall("v1"), Duration("PT1M"));
        if (throws)
            _youTube.Json(SecondPageCall, "this is not json");
        else
            _youTube.Status(SecondPageCall, HttpStatusCode.BadGateway);

        // Half a course looks complete to students, and nothing in the dashboard can add the missing lessons.
        AssertFailure(await HandleAsync(), 502, "تعذر قراءة كل دروس القائمة من يوتيوب، فلم يُحفظ الكورس. حاول مرة أخرى بعد قليل.");
    }

    [Fact]
    public async Task Handle_WhenYouTubeRefusesALesson_SavesNothing()
    {
        await SeedCategoryAsync();
        SetupPlaylist();
        _youTube.Json(FirstPageCall, Page(null, Item("v1"), Item("v2")));
        _youTube.Json(DurationCall("v1"), Duration("PT1M"));
        _youTube.Status(DurationCall("v2"), HttpStatusCode.Forbidden);

        AssertFailure(await HandleAsync(), 502, "تعذر قراءة كل دروس القائمة من يوتيوب، فلم يُحفظ الكورس. حاول مرة أخرى بعد قليل.");
    }

    [Fact]
    public async Task Handle_RetriesPlaylistDetailsAfterAnErrorStatus()
    {
        await SeedCategoryAsync();
        _youTube.Status(PlaylistCall, HttpStatusCode.ServiceUnavailable);
        _youTube.Status(PlaylistCall, HttpStatusCode.ServiceUnavailable);
        SetupPlaylist();
        _youTube.Json(FirstPageCall, Page(null, Item("v1")));
        _youTube.Json(DurationCall("v1"), Duration("PT1M"));

        var response = await HandleAsync();

        Assert.Equal(200, response.StatusCode);
        Assert.Equal(3, _youTube.Calls.Count(call => call == PlaylistCall));
    }

    [Fact]
    public async Task Handle_GivesUpAfterThreePlaylistFailuresWithoutSaving()
    {
        await SeedCategoryAsync();
        _youTube.Status(PlaylistCall, HttpStatusCode.InternalServerError);

        var response = await HandleAsync();

        AssertFailure(response, 404, "تعذر الحصول على بيانات قائمة التشغيل من يوتيوب.");
        Assert.Equal([PlaylistCall, PlaylistCall, PlaylistCall], _youTube.Calls);
    }

    [Fact]
    public async Task Handle_WhenPlaylistDoesNotExist_StopsAfterOneCall()
    {
        await SeedCategoryAsync();
        _youTube.Json(PlaylistCall, """{"items":[]}""");

        var response = await HandleAsync();

        AssertFailure(response, 404, "تعذر الحصول على بيانات قائمة التشغيل من يوتيوب.");
        Assert.Equal([PlaylistCall], _youTube.Calls);
    }

    [Fact]
    public async Task Handle_WhenPlaylistHasNoVideos_DoesNotSave()
    {
        await SeedCategoryAsync();
        SetupPlaylist();
        _youTube.Json(FirstPageCall, """{"items":[]}""");

        AssertFailure(await HandleAsync(), 404, "لا توجد فيديوهات في قائمة التشغيل.");
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("https://www.youtube.com/watch?v=v1")]
    public async Task Handle_WhenUrlHasNoPlaylist_DoesNotCallYouTube(string url)
    {
        await SeedCategoryAsync();

        AssertFailure(await HandleAsync(url), 400, "رابط قائمة التشغيل غير صحيح.");
        Assert.Empty(_youTube.Calls);
    }

    [Fact]
    public async Task Handle_WhenCategoryIsMissing_DoesNotCallYouTube()
    {
        AssertFailure(await HandleAsync(), 404, "التصنيف المختار غير موجود.");
        Assert.Empty(_youTube.Calls);
    }

    // The page shows Message, so the reason has to be there.
    private void AssertFailure(ZadElealm.Core.Errors.ApiDataResponse response, int statusCode, string message)
    {
        Assert.Equal(statusCode, response.StatusCode);
        Assert.Equal(message, response.Message);
        Assert.Null(response.Data);
        Assert.Empty(DbContext.Courses);
    }

    private Task<ZadElealm.Core.Errors.ApiDataResponse> HandleAsync(
        string url = PlaylistUrl,
        string? author = null,
        string? language = null)
        => CreateHandler().Handle(
            new CreateCourseCommand(new PlaylistViewModel
            {
                PlaylistUrl = url,
                CategoryId = 1,
                Author = author,
                CourseLanguage = language
            }),
            CancellationToken.None);

    private CreateCourseCommandHandler CreateHandler()
        => new(
            new UnitOfWork(DbContext),
            new YouTubePlaylistClient(
                new HttpClient(_youTube),
                Mock.Of<IOptionsSnapshot<YouTubeOptions>>(options =>
                    options.Value == new YouTubeOptions { ApiKey = "test-key" })),
            NullLogger<CreateCourseCommandHandler>.Instance);

    private async Task SeedCategoryAsync()
    {
        DbContext.Categories.Add(new Category { Id = 1, Name = "الحديث", Description = "وصف", ImageUrl = "c.jpg" });
        await DbContext.SaveChangesAsync();
    }

    private void SetupPlaylist()
        => _youTube.Json(PlaylistCall, """
            {"items":[{"snippet":{"title":"قائمة","description":"وصف","channelTitle":"قناة","thumbnails":{"high":{"url":"https://img/p.jpg"}}}}]}
            """);

    private static string DurationCall(string videoId)
        => $"{Api}videos?part=contentDetails&id={videoId}&key=test-key";

    private static string Duration(string iso)
        => """{"items":[{"contentDetails":{"duration":"ISO"}}]}""".Replace("ISO", iso);

    private static string Page(string? nextPageToken, params string[] items)
        => (nextPageToken is null ? "{" : $"{{\"nextPageToken\":\"{nextPageToken}\",")
           + $"\"items\":[{string.Join(",", items)}]}}";

    private static string Item(string id)
        => """
           {"snippet":{"title":"title ID","description":"description ID","thumbnails":{"high":{"url":"https://img/ID.jpg"}},"resourceId":{"videoId":"ID"}}}
           """.Replace("ID", id);

    /// <summary>Answers each URL with its queued responses in order, repeating the last one.</summary>
    private sealed class StubYouTube : HttpMessageHandler
    {
        private readonly Dictionary<string, Queue<(HttpStatusCode Status, string Body)>> _responses = [];

        public List<string> Calls { get; } = [];

        public void Json(string url, string body) => Enqueue(url, HttpStatusCode.OK, body);

        public void Status(string url, HttpStatusCode status) => Enqueue(url, status, string.Empty);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            Calls.Add(url);
            var queue = _responses[url];
            var (status, body) = queue.Count > 1 ? queue.Dequeue() : queue.Peek();
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }

        private void Enqueue(string url, HttpStatusCode status, string body)
        {
            if (!_responses.TryGetValue(url, out var queue))
                _responses[url] = queue = new Queue<(HttpStatusCode, string)>();
            queue.Enqueue((status, body));
        }
    }
}
