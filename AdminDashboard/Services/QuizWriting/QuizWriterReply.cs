using AdminDashboard.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AdminDashboard.Services.QuizWriting;

/// <summary>Turns the JSON the model wrote into questions an administrator can review.</summary>
internal static class QuizWriterReply
{
    public static readonly object QuestionsSchema = ObjectOf(new Dictionary<string, object>
    {
        ["questions"] = new
        {
            type = "array",
            items = ObjectOf(new Dictionary<string, object>
            {
                ["subtopic"] = Text,
                ["text"] = Text,
                ["correct"] = Text,
                ["wrong"] = new { type = "array", items = Text, minItems = 3, maxItems = 3 },
                ["reason"] = Text,
                ["review_note"] = Text
            })
        }
    });

    public static readonly object TopicSchema = ObjectOf(new Dictionary<string, object> { ["topic"] = Text });

    public static string? ReadTopic(string json)
    {
        var topic = JsonSerializer.Deserialize<TopicReply>(json)?.Topic?.Trim();
        return string.IsNullOrEmpty(topic) || topic.Length > CourseQuizRules.TopicLength ? null : topic;
    }

    public static IReadOnlyList<CourseQuizQuestion> ReadQuestions(
        string json,
        int count,
        IReadOnlyCollection<string> existingQuestions)
    {
        var seen = existingQuestions.Select(CourseQuizRules.Comparable).ToHashSet();
        var usable = (JsonSerializer.Deserialize<QuestionsReply>(json)?.Questions ?? [])
            .Where(IsUsable)
            .Where(question => seen.Add(CourseQuizRules.Comparable(question.Text)))
            .Take(count)
            .ToList();

        // Every position is used equally often, so the place of an answer gives nothing away.
        var positions = Enumerable.Range(0, usable.Count)
            .Select(index => index % CourseQuizRules.ChoicesPerQuestion)
            .ToArray();
        Random.Shared.Shuffle(positions);

        return usable.Select((question, index) => ToQuestion(question, positions[index])).ToList();
    }

    private static bool IsUsable(QuestionReply question)
    {
        if (string.IsNullOrWhiteSpace(question.Text) || question.Text.Trim().Length > CourseQuizRules.TextLength)
            return false;

        string?[] choices = [question.Correct, .. question.Wrong ?? []];
        return choices.Length == CourseQuizRules.ChoicesPerQuestion
               && choices.All(choice => !string.IsNullOrWhiteSpace(choice) && choice.Trim().Length <= CourseQuizRules.ChoiceLength)
               && choices.Select(CourseQuizRules.Comparable).Distinct().Count() == choices.Length;
    }

    private static CourseQuizQuestion ToQuestion(QuestionReply question, int correctIndex)
    {
        var choices = question.Wrong!.Select(choice => (string?)choice!.Trim()).ToList();
        choices.Insert(correctIndex, question.Correct!.Trim());

        return new CourseQuizQuestion
        {
            Subtopic = Shorten(question.Subtopic, CourseQuizRules.SubtopicLength),
            Text = question.Text!.Trim(),
            Choices = choices,
            CorrectIndex = correctIndex,
            Reason = Shorten(question.Reason, CourseQuizRules.TextLength),
            ReviewNote = Shorten(question.ReviewNote, CourseQuizRules.TextLength)
        };
    }

    private static string? Shorten(string? text, int length)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;

        return trimmed.Length <= length ? trimmed : trimmed[..length];
    }

    private static object Text => new { type = "string" };

    private static object ObjectOf(Dictionary<string, object> properties)
        => new { type = "object", properties, required = properties.Keys };

    private sealed record TopicReply([property: JsonPropertyName("topic")] string? Topic);

    private sealed record QuestionsReply([property: JsonPropertyName("questions")] List<QuestionReply>? Questions);

    private sealed record QuestionReply(
        [property: JsonPropertyName("subtopic")] string? Subtopic,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("correct")] string? Correct,
        [property: JsonPropertyName("wrong")] List<string?>? Wrong,
        [property: JsonPropertyName("reason")] string? Reason,
        [property: JsonPropertyName("review_note")] string? ReviewNote);
}
