using AdminDashboard.Commands.CourseQuizCommand;
using AdminDashboard.Mappers;
using AdminDashboard.Models;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Core.Specifications.Quiz;

namespace AdminDashboard.Handlers.CourseQuizHandler;

public sealed class PublishCourseQuizCommandHandler : IRequestHandler<PublishCourseQuizCommand, ApiResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IQuizService _quizService;

    public PublishCourseQuizCommandHandler(IUnitOfWork unitOfWork, IQuizService quizService)
    {
        _unitOfWork = unitOfWork;
        _quizService = quizService;
    }

    public async Task<ApiResponse> Handle(PublishCourseQuizCommand request, CancellationToken cancellationToken)
    {
        var draft = await _unitOfWork.Repository<CourseQuizDraft>()
            .GetEntityWithSpecAsync(new CourseQuizDraftSpecification(request.CourseId), cancellationToken);
        if (draft == null)
            return new ApiResponse(404);

        var form = draft.ToForm();
        var problem = CourseQuizRules.FindProblem(form);
        if (problem != null)
            return new ApiResponse(400, problem);
        if (!request.Reviewed)
            return new ApiResponse(400, "راجع الأسئلة كلها، ثم ضع علامة على «راجعت كل الأسئلة».");

        var result = await _quizService.PublishCourseQuizAsync(form.ToQuiz());
        if (result.StatusCode != 200)
            return result;

        draft.PublishedAtUtc = DateTime.UtcNow;
        await _unitOfWork.Complete(cancellationToken);
        return result;
    }
}
