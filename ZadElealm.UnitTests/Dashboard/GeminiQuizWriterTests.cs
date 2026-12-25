using AdminDashboard.Options;
using AdminDashboard.Services.QuizWriting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System.Net;
using System.Text.Json;
using Xunit;

namespace ZadElealm.UnitTests.Dashboard;

/// <summary>Gemini is always a stub: no test here touches the network.</summary>
public sealed class GeminiQuizWriterTests
{
    private readonly StubGemini _gemini = new();

    [Fact]
    public async Task WriteQuestions_SendsTheTopicAndKeepsTheKeyOutOfTheAddress()
    {
        _gemini.Answers(Reply(Questions(Question("س١"))));

        await Writer().WriteQuestionsAsync("أحكام الزكاة", 3, ["سؤال موجود"], CancellationToken.None);

        var call = Assert.Single(_gemini.Calls);
        Assert.Equal("https://generativelanguage.googleapis.com/v1beta/models/first:generateContent", call.Url);
        Assert.Equal("test-key", call.Key);
        using var body = JsonDocument.Parse(call.Body);
        var prompt = body.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString();
        Assert.Contains("الموضوع: أحكام الزكاة", prompt);
        Assert.Contains("عدد الأسئلة المطلوب: 3", prompt);
        Assert.Contains("- سؤال موجود", prompt);
        var settings = body.RootElement.GetProperty("generationConfig");
        Assert.Equal("application/json", settings.GetProperty("responseMimeType").GetString());
        Assert.Equal("object", settings.GetProperty("responseJsonSchema").GetProperty("type").GetString());
    }

    [Fact]
    public async Task WriteQuestions_MarksTheRightAnswerWhereverItLands()
    {
        _gemini.Answers(Reply(Questions([.. Enumerable.Range(1, 20).Select(number => Question($"س{number}"))])));

        var questions = await Writer().WriteQuestionsAsync("الزكاة", 20, [], CancellationToken.None);

        Assert.Equal(20, questions.Count);
        Assert.All(questions, question => Assert.Equal("صحيحة", question.Choices[question.CorrectIndex!.Value]));
        Assert.All(questions, question => Assert.Equal(4, question.Choices.Distinct().Count()));
        // Five in each place, so the place of an answer gives nothing away.
        Assert.All(questions.GroupBy(question => question.CorrectIndex), place => Assert.Equal(5, place.Count()));
        Assert.Equal("سبب", questions[0].Reason);
        Assert.Null(questions[0].ReviewNote);
    }

    [Fact]
    public async Task WriteQuestions_DropsRepeatedUnusableAndExtraQuestions()
    {
        _gemini.Answers(Reply(Questions(
            Question("موجود  من قبل"),
            Question("إجابتان متطابقتان", wrong: ["أ", "أ", "ب"]),
            Question("إجابة ناقصة", wrong: ["أ", "ب"]),
            Question(new string('س', 501)),
            Question("جيد"),
            Question("جيد"),
            Question("جيد أيضًا"),
            Question("زائد"))));

        var questions = await Writer().WriteQuestionsAsync("الزكاة", 2, ["موجود من قبل"], CancellationToken.None);

        Assert.Equal(["جيد", "جيد أيضًا"], questions.Select(question => question.Text));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task ABusyModel_IsReplacedByTheNextOne(HttpStatusCode status)
    {
        _gemini.Answers("{}", status);
        _gemini.Answers(Reply(Questions(Question("س"))));

        Assert.Single(await Writer().WriteQuestionsAsync("الزكاة", 1, [], CancellationToken.None));
        Assert.EndsWith("/second:generateContent", _gemini.Calls[1].Url);
    }

    [Theory]
    [InlineData("""{"promptFeedback":{"blockReason":"OTHER"}}""")]
    [InlineData("""{"candidates":[{"finishReason":"MAX_TOKENS","content":{"parts":[{"text":"{\"questions\":[]}"}]}}]}""")]
    [InlineData("""{"candidates":[{"finishReason":"SAFETY"}]}""")]
    [InlineData("""{"candidates":[{"finishReason":"STOP","content":{"parts":[{"text":"{\"questions\":[]}"}]}}]}""")]
    [InlineData("not json")]
    public async Task AnUnusableReply_IsReportedAfterEveryModelWasTried(string reply)
    {
        _gemini.Answers(reply);
        _gemini.Answers(reply);

        var failure = await Assert.ThrowsAsync<QuizWriterException>(
            () => Writer().WriteQuestionsAsync("الزكاة", 1, [], CancellationToken.None));

        Assert.Equal("خدمة Gemini مشغولة الآن. حاول مرة أخرى بعد قليل.", failure.Message);
        Assert.Equal(2, _gemini.Calls.Count);
    }

    [Fact]
    public async Task ARejectedKey_IsReportedAtOnce()
    {
        _gemini.Answers("""{"error":{"details":[{"reason":"API_KEY_INVALID"}]}}""", HttpStatusCode.BadRequest);

        var failure = await Assert.ThrowsAsync<QuizWriterException>(
            () => Writer().WriteQuestionsAsync("الزكاة", 1, [], CancellationToken.None));

        Assert.Contains("المفتاح", failure.Message);
        Assert.Single(_gemini.Calls);
    }

    [Fact]
    public async Task ASpentQuota_IsReportedAsSuch()
    {
        _gemini.Answers("{}", HttpStatusCode.TooManyRequests);
        _gemini.Answers("{}", HttpStatusCode.ServiceUnavailable);

        var failure = await Assert.ThrowsAsync<QuizWriterException>(
            () => Writer().WriteQuestionsAsync("الزكاة", 1, [], CancellationToken.None));

        Assert.Contains("الحد المسموح", failure.Message);
    }

    [Fact]
    public async Task WithoutAKey_NothingIsSent()
    {
        var writer = Writer(key: "");

        Assert.False(writer.IsConfigured);
        await Assert.ThrowsAsync<QuizWriterException>(() => writer.WriteQuestionsAsync("الزكاة", 1, [], CancellationToken.None));
        Assert.Empty(_gemini.Calls);
    }

    [Theory]
    [InlineData("فقه المواريث", "فقه المواريث")]
    [InlineData("", null)]
    public async Task SuggestTopic_ReturnsNullWhenTheCourseDoesNotShowOne(string answer, string? expected)
    {
        _gemini.Answers(Reply(new { topic = answer }));

        var topic = await Writer().SuggestTopicAsync(
            new CourseOutline("دورة", null, "الفقه", ["الدرس الأول"]), CancellationToken.None);

        Assert.Equal(expected, topic);
        Assert.EndsWith("/quick:generateContent", Assert.Single(_gemini.Calls).Url);
    }

    private GeminiQuizWriter Writer(string key = "test-key")
    {
        var options = new GeminiOptions { ApiKey = key, Models = ["first", "second"], QuickModel = "quick" };
        return new GeminiQuizWriter(
            new HttpClient(_gemini),
            Mock.Of<IOptionsSnapshot<GeminiOptions>>(snapshot => snapshot.Value == options),
            NullLogger<GeminiQuizWriter>.Instance);
    }

    private static object Question(string text, string[]? wrong = null)
        => new { subtopic = "باب", text, correct = "صحيحة", wrong = wrong ?? ["أ", "ب", "ج"], reason = "سبب", review_note = "" };

    private static object Questions(params object[] questions) => new { questions };

    // The model's thinking comes first and is not part of the answer.
    private static string Reply(object answer) => JsonSerializer.Serialize(new
    {
        candidates = new[]
        {
            new
            {
                finishReason = "STOP",
                content = new { parts = new object[] { new { text = "تفكير", thought = true }, new { text = JsonSerializer.Serialize(answer) } } }
            }
        }
    });

    private sealed class StubGemini : HttpMessageHandler
    {
        private readonly Queue<(string Body, HttpStatusCode Status)> _answers = new();

        public List<(string Url, string Key, string Body)> Calls { get; } = [];

        public void Answers(string body, HttpStatusCode status = HttpStatusCode.OK) => _answers.Enqueue((body, status));

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls.Add((
                request.RequestUri!.ToString(),
                request.Headers.GetValues("x-goog-api-key").Single(),
                await request.Content!.ReadAsStringAsync(cancellationToken)));
            var (body, status) = _answers.Dequeue();
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }
}
