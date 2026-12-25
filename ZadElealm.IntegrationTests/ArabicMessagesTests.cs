using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ZadElealm.Core.Models;
using ZadElealm.Repository.Data.Datbases;

namespace ZadElealm.IntegrationTests;

/// <summary>The student app shows <c>message</c> and <c>errors</c> as they are, so both must be readable Arabic.</summary>
public sealed class ArabicMessagesTests : IClassFixture<ZadElealmApiFactory>
{
    private readonly ZadElealmApiFactory _factory;

    public ArabicMessagesTests(ZadElealmApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/api/Account/register", """{"displayName":"","email":"not-an-email","password":""}""")]
    [InlineData("/api/Account/register", "{}")]
    [InlineData("/api/Account/login", "{}")]
    [InlineData("/api/Account/reset-password", """{"email":"x","newPassword":"12345678","confirmPassword":"87654321"}""")]
    [InlineData("/api/Account/change-password", """{"currentPassword":"","newPassword":"123"}""")]
    [InlineData("/api/Account/update-profile", """{"displayName":"ا","phoneNumber":"abc"}""")]
    [InlineData("/api/Account/verify-otp", null)]
    [InlineData("/api/Account/forget-password", null)]
    [InlineData("/api/Rating", """{"value":9,"courseId":1}""")]
    [InlineData("/api/Rating", """{"value":"five","courseId":1}""")]
    [InlineData("/api/Rating", "{broken")]
    [InlineData("/api/Rating", "")]
    [InlineData("/api/Reply/review/1", """{"replyText":"ا"}""")]
    [InlineData("/api/Review", """{"reviewText":"قصير","courseId":1}""")]
    [InlineData("/api/VideoProgress/update", """{"videoId":1,"watchedSeconds":-1}""")]
    public async Task RejectedInput_IsExplainedInArabic(string url, string? body)
    {
        using var client = CreateStudentClient();

        var response = await client.PostAsync(url, body == null ? null : Json(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        AssertArabic(answer.RootElement.GetProperty("message").GetString());
        var errors = answer.RootElement.GetProperty("errors").EnumerateArray().Select(error => error.GetString()).ToList();
        Assert.NotEmpty(errors);
        Assert.All(errors, AssertArabic);
    }

    [Fact]
    public async Task APasswordTheAccountRulesRefuse_IsExplainedInArabic()
    {
        using var client = CreateStudentClient();

        var response = await client.PostAsync("/api/Account/register", Json(
            $$"""{"displayName":"طالب جديد","email":"short-{{Guid.NewGuid():N}}@test.com","password":"123"}"""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "فشل في إنشاء الحساب: يجب ألا تقل كلمة المرور عن ٨ أحرف",
            await ReadMessageAsync(response));
    }

    [Theory]
    [InlineData("GET", "/api/Rank/dashboard", false, 401)]
    [InlineData("GET", "/api/no-such-page", true, 404)]
    [InlineData("POST", "/api/Rank/update", true, 403)]
    [InlineData("DELETE", "/api/Reply/999999", true, 404)]
    [InlineData("GET", "/api/Rank/calculate", true, 200)]
    [InlineData("GET", "/api/Notification", true, 200)]
    public async Task EveryAnswer_CarriesAnArabicMessage(string method, string url, bool signedIn, int expectedStatus)
    {
        using var client = signedIn ? CreateStudentClient() : CreateClient();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(expectedStatus, (int)response.StatusCode);
        AssertArabic(await ReadMessageAsync(response));
    }

    [Fact]
    public async Task WatchingAVideoThatIsNotAvailable_SaysWhyInTheMessage()
    {
        using var client = CreateStudentClient();
        var (firstVideo, secondVideo) = await AddCourseWithTwoVideosAsync();

        await AssertRefusedAsync(client, 999999, HttpStatusCode.NotFound, "الفيديو غير موجود");
        await AssertRefusedAsync(client, firstVideo, HttpStatusCode.Forbidden, "أنت غير مسجل في هذه الدورة");

        await EnrollStudentAsync(firstVideo);
        await AssertRefusedAsync(client, secondVideo, HttpStatusCode.Forbidden, "يجب عليك إكمال الفيديوهات السابقة أولاً");
    }

    private static async Task AssertRefusedAsync(HttpClient client, int videoId, HttpStatusCode status, string message)
    {
        var response = await client.PostAsJsonAsync("/api/VideoProgress/update", new { videoId, watchedSeconds = 1 });

        Assert.Equal(status, response.StatusCode);
        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(message, answer.RootElement.GetProperty("message").GetString());
        Assert.Equal(JsonValueKind.Null, answer.RootElement.GetProperty("data").ValueKind);
    }

    private async Task<(int First, int Second)> AddCourseWithTwoVideosAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var course = await dbContext.Courses.FirstAsync();
        Video NewVideo(int order) => new()
        {
            Title = $"درس {order}",
            Description = "وصف الدرس",
            VideoUrl = $"https://example.test/{order}",
            ThumbnailUrl = $"https://example.test/{order}.jpg",
            VideoDuration = TimeSpan.FromMinutes(5),
            OrderInCourse = order,
            CourseId = course.Id
        };
        var first = NewVideo(1);
        var second = NewVideo(2);
        dbContext.AddRange(first, second);
        await dbContext.SaveChangesAsync();
        return (first.Id, second.Id);
    }

    private async Task EnrollStudentAsync(int videoId)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var courseId = await dbContext.Set<Video>().Where(video => video.Id == videoId).Select(video => video.CourseId).SingleAsync();
        var userId = await dbContext.Users.Where(user => user.Email == "user@test.com").Select(user => user.Id).SingleAsync();
        dbContext.Add(new Enrollment { CourseId = courseId, AppUserId = userId });
        await dbContext.SaveChangesAsync();
    }

    private static void AssertArabic(string? message)
    {
        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.Matches(@"\p{IsArabic}", message);
        Assert.False(Regex.IsMatch(message, "[A-Za-z]"), message);
    }

    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response)
    {
        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return answer.RootElement.GetProperty("message").GetString();
    }

    private static StringContent Json(string body) => new(body, System.Text.Encoding.UTF8, "application/json");

    private HttpClient CreateStudentClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.GenerateToken("User"));
        return client;
    }

    private HttpClient CreateClient()
        => _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
}
