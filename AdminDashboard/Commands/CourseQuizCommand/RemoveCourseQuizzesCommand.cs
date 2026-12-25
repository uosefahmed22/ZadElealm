using MediatR;

namespace AdminDashboard.Commands.CourseQuizCommand;

/// <summary>Returns how many quizzes were removed.</summary>
public sealed class RemoveCourseQuizzesCommand : IRequest<int>
{
    public IReadOnlyCollection<int> QuizIds { get; init; } = [];
}
