using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.CourseQuizCommand;

/// <summary>Shows the saved draft to students. Nothing else does.</summary>
public sealed class PublishCourseQuizCommand : IRequest<ApiResponse>
{
    public int CourseId { get; init; }

    /// <summary>The administrator stated that they read every question.</summary>
    public bool Reviewed { get; init; }
}
