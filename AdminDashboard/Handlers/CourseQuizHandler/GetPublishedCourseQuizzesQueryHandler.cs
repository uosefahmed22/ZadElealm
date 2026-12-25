using AdminDashboard.Models;
using AdminDashboard.Queries.CourseQuizQuery;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ZadElealm.Repository.Data.Datbases;

namespace AdminDashboard.Handlers.CourseQuizHandler;

public sealed class GetPublishedCourseQuizzesQueryHandler
    : IRequestHandler<GetPublishedCourseQuizzesQuery, IReadOnlyList<PublishedCourseQuiz>>
{
    private readonly AppDbContext _dbContext;

    public GetPublishedCourseQuizzesQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PublishedCourseQuiz>> Handle(
        GetPublishedCourseQuizzesQuery request,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Quizzes
            .AsNoTracking()
            .OrderBy(quiz => quiz.Course.Name)
            .ThenBy(quiz => quiz.Id)
            .Select(quiz => new PublishedCourseQuiz(
                quiz.Id,
                quiz.Name,
                quiz.CourseId,
                quiz.Course.Name,
                quiz.Questions.Count,
                quiz.Progresses.Count))
            .ToListAsync(cancellationToken);
    }
}
