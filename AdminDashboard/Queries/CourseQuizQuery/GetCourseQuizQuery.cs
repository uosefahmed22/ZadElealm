using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.CourseQuizQuery;

/// <summary>Returns null when the course does not exist.</summary>
public sealed class GetCourseQuizQuery : IRequest<CourseQuizPageModel?>
{
    public int CourseId { get; init; }
}
