using AdminDashboard.Mappers;
using AdminDashboard.Models;
using AdminDashboard.Queries.CourseQuizQuery;
using AdminDashboard.Services.QuizWriting;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Quiz;
using ZadElealm.Repository.Data.Datbases;

namespace AdminDashboard.Handlers.CourseQuizHandler;

public sealed class GetCourseQuizQueryHandler : IRequestHandler<GetCourseQuizQuery, CourseQuizPageModel?>
{
    private readonly AppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IQuizWriter _quizWriter;

    public GetCourseQuizQueryHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IQuizWriter quizWriter)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _quizWriter = quizWriter;
    }

    public async Task<CourseQuizPageModel?> Handle(GetCourseQuizQuery request, CancellationToken cancellationToken)
    {
        var course = await _dbContext.Courses.AsNoTracking()
            .Where(course => course.Id == request.CourseId)
            .Select(course => new { course.Name, course.Author, CategoryName = course.Category.Name })
            .FirstOrDefaultAsync(cancellationToken);
        if (course == null)
            return null;

        var draft = await _unitOfWork.Repository<CourseQuizDraft>()
            .GetEntityWithSpecNoTrackingAsync(new CourseQuizDraftSpecification(request.CourseId), cancellationToken);
        var published = await _unitOfWork.Repository<Quiz>()
            .GetEntityWithSpecNoTrackingAsync(new PublishedCourseQuizSpecification(request.CourseId), cancellationToken);

        return new CourseQuizPageModel
        {
            CourseName = course.Name,
            Author = course.Author,
            CategoryName = course.CategoryName,
            IsPublished = published != null,
            HasUnpublishedChanges = draft != null && !(draft.PublishedAtUtc >= draft.UpdatedAtUtc),
            CanUseAi = _quizWriter.IsConfigured,
            Form = draft?.ToForm() ?? published?.ToForm() ?? new CourseQuizForm { CourseId = request.CourseId }
        };
    }
}
