using AdminDashboard.Commands.CourseQuizCommand;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications;

namespace AdminDashboard.Handlers.CourseQuizHandler;

public sealed class RemoveCourseQuizzesCommandHandler : IRequestHandler<RemoveCourseQuizzesCommand, int>
{
    private readonly IUnitOfWork _unitOfWork;

    public RemoveCourseQuizzesCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(RemoveCourseQuizzesCommand request, CancellationToken cancellationToken)
    {
        var quizzes = await _unitOfWork.Repository<Quiz>().GetAllWithSpecAsync(
            new BaseSpecification<Quiz>(quiz => request.QuizIds.Contains(quiz.Id)),
            cancellationToken);

        // Hidden rather than erased: removing the rows would erase the results and certificates earned in them.
        foreach (var quiz in quizzes)
            quiz.IsDeleted = true;

        await _unitOfWork.Complete(cancellationToken);
        return quizzes.Count;
    }
}
