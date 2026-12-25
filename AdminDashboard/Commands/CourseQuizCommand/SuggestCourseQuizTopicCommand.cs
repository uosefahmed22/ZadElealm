using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.CourseQuizCommand;

/// <summary>Fills in the saved draft's topic from the course's name and lessons.</summary>
public sealed class SuggestCourseQuizTopicCommand : IRequest<ApiResponse>
{
    public int CourseId { get; init; }
}
