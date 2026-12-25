using AdminDashboard.Models;
using AdminDashboard.Options;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AdminDashboard.Services.QuizWriting;

public sealed class GeminiQuizWriter : IQuizWriter
{
    private const string ApiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";
    private const int LessonsSent = 80;
    private const int DescriptionSent = 1500;

    // A busy model can hold a request open for minutes. Moving on to the next one is quicker.
    private static readonly TimeSpan TimePerModel = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan TimeForAllModels = TimeSpan.FromSeconds(240);

    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiQuizWriter> _logger;

    // A snapshot, so a key changed in the settings file is picked up without a restart.
    public GeminiQuizWriter(
        HttpClient httpClient,
        IOptionsSnapshot<GeminiOptions> options,
        ILogger<GeminiQuizWriter> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public Task<string?> SuggestTopicAsync(CourseOutline course, CancellationToken cancellationToken)
    {
        var description = course.Description is { Length: > DescriptionSent } text ? text[..DescriptionSent] : course.Description;
        var prompt = new StringBuilder()
            .AppendLine($"اسم الدورة: {course.Name}")
            .AppendLine($"التصنيف: {course.Category}")
            .AppendLine($"الوصف: {description}")
            .AppendLine("أسماء الدروس:")
            .AppendJoin('\n', course.Lessons.Take(LessonsSent).Select(lesson => $"- {lesson}"))
            .ToString();

        return AskAsync(
            [_options.QuickModel, .. _options.ModelsToTry],
            QuizWriterPrompts.Topic,
            prompt,
            QuizWriterReply.TopicSchema,
            "low",
            QuizWriterReply.ReadTopic,
            cancellationToken);
    }

    public Task<IReadOnlyList<CourseQuizQuestion>> WriteQuestionsAsync(
        string topic,
        int count,
        IReadOnlyCollection<string> existingQuestions,
        CancellationToken cancellationToken)
    {
        var prompt = new StringBuilder()
            .AppendLine($"الموضوع: {topic}")
            .AppendLine($"عدد الأسئلة المطلوب: {count}");
        if (existingQuestions.Count > 0)
            prompt.AppendLine("أسئلة موجودة، لا تكررها ولا تكرر فكرتها:")
                .AppendJoin('\n', existingQuestions.Select(question => $"- {question}"));

        return AskAsync(
            _options.ModelsToTry,
            QuizWriterPrompts.Questions,
            prompt.ToString(),
            QuizWriterReply.QuestionsSchema,
            "medium",
            json => QuizWriterReply.ReadQuestions(json, count, existingQuestions) is { Count: > 0 } questions
                ? questions
                : throw new JsonException("The reply holds no usable question."),
            cancellationToken);
    }

    private async Task<T> AskAsync<T>(
        IReadOnlyList<string> models,
        string instructions,
        string prompt,
        object schema,
        string thinkingLevel,
        Func<string, T> read,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            throw new QuizWriterException("لم يُضف مفتاح الذكاء الاصطناعي إلى إعدادات لوحة الإدارة.");

        var body = JsonSerializer.Serialize(new
        {
            systemInstruction = new { parts = new[] { new { text = instructions } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new
            {
                responseMimeType = "application/json",
                responseJsonSchema = schema,
                thinkingConfig = new { thinkingLevel }
            }
        });

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeForAllModels);
        var outOfQuota = false;
        Exception? lastFailure = null;
        foreach (var model in models)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
            timeout.CancelAfter(TimePerModel);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{ApiBaseUrl}/{model}:generateContent");
                request.Headers.Add("x-goog-api-key", _options.ApiKey.Trim());
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");

                using var response = await _httpClient.SendAsync(request, timeout.Token);
                var reply = await response.Content.ReadAsStringAsync(timeout.Token);
                if (response.IsSuccessStatusCode)
                    return read(ReadText(reply));

                _logger.LogWarning("Gemini model {Model} answered {StatusCode}.", model, (int)response.StatusCode);
                if (IsKeyRejected(response.StatusCode, reply))
                    throw new QuizWriterException("رفضت خدمة Gemini المفتاح المستخدم. تأكد من المفتاح في إعدادات لوحة الإدارة.");

                outOfQuota |= response.StatusCode == HttpStatusCode.TooManyRequests;
            }
            catch (Exception exception) when (
                exception is HttpRequestException or JsonException or OperationCanceledException
                && !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(exception, "Gemini model {Model} gave no usable answer.", model);
                lastFailure = exception;
            }
        }

        throw new QuizWriterException(
            outOfQuota
                ? "انتهى الحد المسموح به من خدمة Gemini الآن. حاول لاحقًا أو فعّل الدفع في حسابك لديها."
                : "خدمة Gemini مشغولة الآن. حاول مرة أخرى بعد قليل.",
            lastFailure);
    }

    // A reply that was cut off or blocked may still hold text, but not the whole answer.
    private static string ReadText(string reply)
    {
        using var document = JsonDocument.Parse(reply);
        if (!document.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            throw new JsonException("The reply holds no candidate.");

        var candidate = candidates[0];
        var finishReason = candidate.TryGetProperty("finishReason", out var reason) ? reason.GetString() : null;
        if (finishReason != "STOP" ||
            !candidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts))
            throw new JsonException($"The reply is not complete. Finish reason: {finishReason}.");

        return string.Concat(parts.EnumerateArray()
            .Where(part => !(part.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True))
            .Select(part => part.TryGetProperty("text", out var text) ? text.GetString() : null));
    }

    private static bool IsKeyRejected(HttpStatusCode statusCode, string reply)
        => statusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
           || (statusCode == HttpStatusCode.BadRequest && reply.Contains("API_KEY_INVALID"));
}
