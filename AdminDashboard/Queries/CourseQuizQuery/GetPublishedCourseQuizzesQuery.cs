using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.CourseQuizQuery;

public sealed class GetPublishedCourseQuizzesQuery : IRequest<IReadOnlyList<PublishedCourseQuiz>>;
