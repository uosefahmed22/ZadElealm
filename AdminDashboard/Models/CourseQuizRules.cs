using ZadElealm.Core.Localization;

namespace AdminDashboard.Models;

/// <summary>What a course quiz must hold before students may see it, and the words that introduce it to them.</summary>
public static class CourseQuizRules
{
    public const int QuestionsPerQuiz = 20;
    public const int ChoicesPerQuestion = 4;
    public const int TopicLength = 80;
    public const int SubtopicLength = 100;
    public const int TextLength = 500;
    public const int ChoiceLength = 200;

    private const string NamePrefix = "الاختبار العام في ";

    /// <summary>Printed on the certificate too.</summary>
    public static string NameFor(string? topic) => NamePrefix + topic?.Trim();

    /// <summary>Whether a quiz got its name from <see cref="NameFor"/>, and so was published from the course page.</summary>
    public static bool IsOwnName(string quizName) => quizName.StartsWith(NamePrefix, StringComparison.Ordinal);

    public static string? TopicFrom(string quizName)
        => IsOwnName(quizName) && quizName.Length - NamePrefix.Length <= TopicLength
            ? quizName[NamePrefix.Length..]
            : null;

    public static string IntroductionFor(string? topic)
        => $"بارك الله فيك على إتمام الدورة. هذه أسئلة عامة في {topic?.Trim()}، يُنتظر ممن درس هذا الموضوع أن يعرفها، " +
           "وقد لا يكون بعضها ورد بنصه في الدروس. اقرأ كل سؤال بتأنٍّ، ونسأل الله لك التوفيق.";

    /// <summary>Returns the first thing that keeps the quiz from being published, or null when it is ready.</summary>
    public static string? FindProblem(CourseQuizForm form)
    {
        if (string.IsNullOrWhiteSpace(form.Topic))
            return "اكتب موضوع الاختبار أولًا.";
        if (form.Questions.Count != QuestionsPerQuiz)
            return $"الاختبار يحتاج إلى {ArabicNumerals.Format(QuestionsPerQuiz)} سؤالًا، وفيه الآن {ArabicNumerals.Format(form.Questions.Count)}.";

        var seen = new HashSet<string>();
        for (var index = 0; index < form.Questions.Count; index++)
        {
            var problem = FindProblem(form.Questions[index])
                          ?? (seen.Add(Comparable(form.Questions[index].Text)) ? null : "مكرر.");
            if (problem != null)
                return $"السؤال رقم {ArabicNumerals.Format(index + 1)}: {problem}";
        }

        return null;
    }

    public static string Comparable(string? text)
        => string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string? FindProblem(CourseQuizQuestion question)
    {
        if (string.IsNullOrWhiteSpace(question.Text))
            return "نصه فارغ.";
        if (question.Text.Length > TextLength)
            return "نصه أطول من المسموح.";
        if (question.Choices.Count != ChoicesPerQuestion || question.Choices.Any(string.IsNullOrWhiteSpace))
            return "اكتب إجاباته الأربع كلها.";
        if (question.Choices.Any(choice => choice!.Length > ChoiceLength))
            return "إحدى إجاباته أطول من المسموح.";
        if (question.Choices.Select(Comparable).Distinct().Count() != ChoicesPerQuestion)
            return "فيه إجابتان متطابقتان.";

        return question.CorrectIndex is >= 0 and < ChoicesPerQuestion ? null : "حدد إجابته الصحيحة.";
    }
}
