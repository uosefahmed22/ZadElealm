namespace ZadElealm.Core.Models;

/// <summary>
/// The course quiz as the administrator is preparing it. Kept apart from <see cref="Quiz"/>, which students
/// see as soon as it is saved, so questions under review can never reach them.
/// </summary>
public class CourseQuizDraft : BaseEntity
{
    public int CourseId { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string QuestionsJson { get; set; } = "[]";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAtUtc { get; set; }
}
