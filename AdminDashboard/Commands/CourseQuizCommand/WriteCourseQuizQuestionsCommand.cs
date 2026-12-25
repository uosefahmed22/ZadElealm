using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.CourseQuizCommand;

/// <summary>Adds AI questions to the saved draft until it is full. Questions already in it are kept.</summary>
public sealed class WriteCourseQuizQuestionsCommand : IRequest<ApiResponse>
{
    public int CourseId { get; init; }
}
