using System.ComponentModel.DataAnnotations;

namespace AdminDashboard.Models;

/// <summary>The quiz page: the draft being edited and what students see of it.</summary>
public sealed class CourseQuizPageModel
{
    public string CourseName { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public bool IsPublished { get; init; }
    public bool HasUnpublishedChanges { get; init; }
    public bool CanUseAi { get; init; }
    public CourseQuizForm Form { get; set; } = new();
}

/// <summary>What the page posts. A draft may be incomplete, so only lengths are checked until it is published.</summary>
public sealed class CourseQuizForm
{
    public int CourseId { get; set; }

    [StringLength(CourseQuizRules.TopicLength, ErrorMessage = "الموضوع أطول من المسموح.")]
    public string? Topic { get; set; }

    public List<CourseQuizQuestion> Questions { get; set; } = [];
    public bool Reviewed { get; set; }
}

public sealed class CourseQuizQuestion
{
    [StringLength(CourseQuizRules.SubtopicLength, ErrorMessage = "باب السؤال أطول من المسموح.")]
    public string? Subtopic { get; set; }

    [StringLength(CourseQuizRules.TextLength, ErrorMessage = "نص السؤال أطول من المسموح.")]
    public string? Text { get; set; }

    public List<string?> Choices { get; set; } = [];

    /// <summary>Null until a correct answer is chosen.</summary>
    public int? CorrectIndex { get; set; }

    [StringLength(CourseQuizRules.TextLength, ErrorMessage = "سبب الإجابة أطول من المسموح.")]
    public string? Reason { get; set; }

    [StringLength(CourseQuizRules.TextLength, ErrorMessage = "ملاحظة المراجعة أطول من المسموح.")]
    public string? ReviewNote { get; set; }
}
