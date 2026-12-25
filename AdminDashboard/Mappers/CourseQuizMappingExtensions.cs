using AdminDashboard.Models;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using ZadElealm.Core.Models;
using ZadElealm.Core.ServiceDto;

namespace AdminDashboard.Mappers;

public static class CourseQuizMappingExtensions
{
    private static readonly JsonSerializerOptions ReadableArabic = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public static List<CourseQuizQuestion> ReadQuestions(this CourseQuizDraft draft)
        => JsonSerializer.Deserialize<List<CourseQuizQuestion>>(draft.QuestionsJson) ?? [];

    /// <summary>Marks the draft as changed only when something in it did.</summary>
    public static void Write(this CourseQuizDraft draft, string? topic, IReadOnlyList<CourseQuizQuestion> questions)
    {
        var newTopic = topic?.Trim() ?? string.Empty;
        if (newTopic.Length > CourseQuizRules.TopicLength)
            newTopic = newTopic[..CourseQuizRules.TopicLength];

        var newQuestions = JsonSerializer.Serialize(questions, ReadableArabic);
        if (draft.Topic == newTopic && draft.QuestionsJson == newQuestions)
            return;

        draft.Topic = newTopic;
        draft.QuestionsJson = newQuestions;
        draft.UpdatedAtUtc = DateTime.UtcNow;
    }

    public static CourseQuizForm ToForm(this CourseQuizDraft draft) => new()
    {
        CourseId = draft.CourseId,
        Topic = draft.Topic,
        Questions = draft.ReadQuestions()
    };

    public static CourseQuizForm ToForm(this Quiz published) => new()
    {
        CourseId = published.CourseId,
        Topic = CourseQuizRules.TopicFrom(published.Name),
        Questions = published.Questions.Select(question => new CourseQuizQuestion
        {
            Text = question.Text,
            Choices = question.Choices.Select(choice => (string?)choice.Text).ToList(),
            CorrectIndex = question.Choices.FindIndex(choice => choice.Id == question.CorrectChoiceId) is >= 0 and var index
                ? index
                : null
        }).ToList()
    };

    /// <summary>Only for a form <see cref="CourseQuizRules.FindProblem(CourseQuizForm)"/> found no problem in.</summary>
    public static CreateQuizDto ToQuiz(this CourseQuizForm form) => new()
    {
        CourseId = form.CourseId,
        Name = CourseQuizRules.NameFor(form.Topic),
        Description = CourseQuizRules.IntroductionFor(form.Topic),
        Questions = form.Questions.Select(question => new CreateQuestionDto
        {
            Text = question.Text!.Trim(),
            CorrectChoiceIndex = question.CorrectIndex!.Value,
            Choices = question.Choices.Select(choice => new CreateChoiceDto { Text = choice!.Trim() }).ToList()
        }).ToList()
    };
}
