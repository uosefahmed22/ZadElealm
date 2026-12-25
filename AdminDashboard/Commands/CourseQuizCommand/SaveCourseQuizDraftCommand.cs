using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Commands.CourseQuizCommand;

/// <summary>Keeps the form as a draft students cannot see. Returns false when the course does not exist.</summary>
public sealed class SaveCourseQuizDraftCommand : IRequest<bool>
{
    public required CourseQuizForm Form { get; init; }
}
