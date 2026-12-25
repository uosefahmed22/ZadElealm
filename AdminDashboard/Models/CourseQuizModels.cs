namespace AdminDashboard.Models;

/// <summary>The quiz part of the course page: the draft being edited and what students see of it.</summary>
public sealed class CourseQuizPageModel
{
    public bool IsPublished { get; init; }
    public bool HasUnpublishedChanges { get; init; }
    public bool CanUseAi { get; init; }
    public CourseQuizForm Form { get; init; } = new();
}

/// <summary>What the page posts. A draft may be incomplete, so nothing is checked until it is published.</summary>
public sealed class CourseQuizForm
{
    public int CourseId { get; set; }
    public string? Topic { get; set; }
    public List<CourseQuizQuestion> Questions { get; set; } = [];
    public bool Reviewed { get; set; }
}

public sealed class CourseQuizQuestion
{
    public string? Subtopic { get; set; }
    public string? Text { get; set; }
    public List<string?> Choices { get; set; } = [];

    /// <summary>Null until a correct answer is chosen.</summary>
    public int? CorrectIndex { get; set; }

    public string? Reason { get; set; }
    public string? ReviewNote { get; set; }
}
