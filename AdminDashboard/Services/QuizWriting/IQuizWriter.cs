using AdminDashboard.Models;

namespace AdminDashboard.Services.QuizWriting;

/// <summary>Drafts quiz content with AI. What it returns is a suggestion the administrator reviews.</summary>
public interface IQuizWriter
{
    /// <summary>False when no API key is set. Questions can still be written by hand.</summary>
    bool IsConfigured { get; }

    /// <summary>Returns null when the course's texts do not show what it is about.</summary>
    /// <exception cref="QuizWriterException">The service gave no usable answer.</exception>
    Task<string?> SuggestTopicAsync(CourseOutline course, CancellationToken cancellationToken);

    /// <summary>May return fewer questions than asked for: unusable and repeated ones are dropped.</summary>
    /// <exception cref="QuizWriterException">The service gave no usable answer.</exception>
    Task<IReadOnlyList<CourseQuizQuestion>> WriteQuestionsAsync(
        string topic,
        int count,
        IReadOnlyCollection<string> existingQuestions,
        CancellationToken cancellationToken);
}

public sealed record CourseOutline(string Name, string? Description, string? Category, IReadOnlyList<string> Lessons);

/// <summary>Its message is written for the administrator.</summary>
public sealed class QuizWriterException(string message, Exception? innerException = null)
    : Exception(message, innerException);
