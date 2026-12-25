using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ZadElealm.IntegrationTests;

/// <summary>
/// Pins what each endpoint answers when the token is valid but its account no longer exists.
/// The answers differ on purpose here: the clients already depend on them.
/// </summary>
public sealed class UnknownStudentContractTests : IClassFixture<ZadElealmApiFactory>
{
    private const string NotFoundMessage = "المستخدم غير موجود";
    private readonly ZadElealmApiFactory _factory;

    public UnknownStudentContractTests(ZadElealmApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("GET", "/api/Account/current-user", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Account/update-profile-image", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Account/get-User-Profile", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Account/send-email-otp", """{"newEmail":"next@test.com","password":"x"}""", 401, NotFoundMessage)]
    [InlineData("POST", "/api/Account/update-email", """{"newEmail":"next@test.com","token":"1"}""", 401, NotFoundMessage)]
    [InlineData("POST", "/api/Account/change-password", """{"currentPassword":"12345678","newPassword":"123456789"}""", 404, NotFoundMessage)]
    [InlineData("POST", "/api/Account/update-profile", """{"displayName":"طالب"}""", 404, NotFoundMessage)]
    [InlineData("DELETE", "/api/Account/delete-account", """{"password":"x"}""", 404, NotFoundMessage)]
    [InlineData("GET", "/api/Achievements/mine", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Achievements/check-in", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Assessment", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Assessment/1", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Assessment/1/submit", """{"studentAnswers":[]}""", 401, NotFoundMessage)]
    [InlineData("GET", "/api/Certificate/user", null, 401, "يجب تسجيل الدخول أولًا")]
    [InlineData("GET", "/api/Certificate/1/file", null, 401, "يجب تسجيل الدخول أولًا")]
    [InlineData("GET", "/api/Course/1", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Enrollment", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Enrollment/1", null, 401, NotFoundMessage)]
    [InlineData("DELETE", "/api/Enrollment/1", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Favorite", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Favorite/1", null, 401, NotFoundMessage)]
    [InlineData("DELETE", "/api/Favorite/1", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Notification", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Notification/1", null, 401, NotFoundMessage)]
    [InlineData("DELETE", "/api/Notification/1", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Notification/mark-all-as-read", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Notification/mark-as-read/1", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Quiz/1", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Quiz/submit", """{"quizId":1,"studentAnswers":[]}""", 401, NotFoundMessage)]
    [InlineData("GET", "/api/Rank/user", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Rank/dashboard", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Rank/calculate", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Rank/update", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Rating", """{"value":5,"courseId":1}""", 401, NotFoundMessage)]
    [InlineData("GET", "/api/Rating/can-rate/1", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Reply/1/like", null, 401, NotFoundMessage)]
    [InlineData("DELETE", "/api/Reply/1", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Reply/review/1", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Reply/review/1", """{"replyText":"رد مناسب"}""", 401, NotFoundMessage)]
    [InlineData("POST", "/api/Report", """{"titleOfTheIssue":"عنوان","description":"وصف كاف للمشكلة","reportType":"Technical"}""", 401, "المستخدم غير مصرح")]
    [InlineData("POST", "/api/Review", """{"reviewText":"مراجعة كافية الطول","courseId":1}""", 401, NotFoundMessage)]
    [InlineData("POST", "/api/Review/1/like", null, 401, NotFoundMessage)]
    [InlineData("DELETE", "/api/Review/1", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Review/user-add-rateing-before/1", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/VideoProgress/update", """{"videoId":1,"watchedSeconds":1}""", 400, NotFoundMessage)]
    [InlineData("GET", "/api/VideoProgress/course/1", null, 400, NotFoundMessage)]
    [InlineData("GET", "/api/VideoProgress/check-eligibility/1", null, 400, NotFoundMessage)]
    [InlineData("GET", "/api/VideoProgress/video/1", null, 400, NotFoundMessage)]
    public async Task TokenForMissingAccount_KeepsTheEndpointAnswer(
        string method, string url, string? body, int expectedStatus, string expectedMessage)
        => await AssertAnswerAsync("nobody@test.com", method, url, body, expectedStatus, expectedMessage);

    [Theory]
    [InlineData("GET", "/api/Account/current-user", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Account/change-password", """{"currentPassword":"12345678","newPassword":"123456789"}""", 401, NotFoundMessage)]
    [InlineData("POST", "/api/Account/update-profile", """{"displayName":"طالب"}""", 401, NotFoundMessage)]
    [InlineData("DELETE", "/api/Account/delete-account", """{"password":"x"}""", 401, NotFoundMessage)]
    [InlineData("GET", "/api/Assessment", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Certificate/user", null, 401, "يجب تسجيل الدخول أولًا")]
    [InlineData("GET", "/api/Favorite", null, 401, NotFoundMessage)]
    [InlineData("POST", "/api/Favorite/1", null, 401, NotFoundMessage)]
    [InlineData("GET", "/api/Rank/dashboard", null, 401, "بيانات الدخول غير مكتملة")]
    [InlineData("POST", "/api/Report", """{"titleOfTheIssue":"عنوان","description":"وصف كاف للمشكلة","reportType":"Technical"}""", 401, "المستخدم غير مصرح")]
    [InlineData("GET", "/api/VideoProgress/video/1", null, 400, NotFoundMessage)]
    public async Task TokenWithoutEmail_KeepsTheEndpointAnswer(
        string method, string url, string? body, int expectedStatus, string expectedMessage)
        => await AssertAnswerAsync(string.Empty, method, url, body, expectedStatus, expectedMessage);

    private async Task AssertAnswerAsync(
        string tokenEmail,
        string method,
        string url,
        string? body,
        int expectedStatus,
        string expectedMessage)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.GenerateTokenForEmail(tokenEmail, "User", "Admin"));
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (body != null)
            request.Content = JsonContent.Create(JsonDocument.Parse(body).RootElement);

        var response = await client.SendAsync(request);
        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(expectedStatus, (int)response.StatusCode);
        Assert.Equal(expectedStatus, answer.RootElement.GetProperty("statusCode").GetInt32());
        Assert.Equal(expectedMessage, answer.RootElement.GetProperty("message").GetString());
    }
}
