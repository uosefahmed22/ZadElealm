using AdminDashboard.Commands.CourseQuizCommand;
using AdminDashboard.Mappers;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Quiz;

namespace AdminDashboard.Handlers.CourseQuizHandler;

public sealed class SaveCourseQuizDraftCommandHandler : IRequestHandler<SaveCourseQuizDraftCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public SaveCourseQuizDraftCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(SaveCourseQuizDraftCommand request, CancellationToken cancellationToken)
    {
        var form = request.Form;
        if (await _unitOfWork.Repository<Course>().GetEntityAsync(form.CourseId, cancellationToken) == null)
            return false;

        var drafts = _unitOfWork.Repository<CourseQuizDraft>();
        var draft = await drafts.GetEntityWithSpecAsync(new CourseQuizDraftSpecification(form.CourseId), cancellationToken);
        if (draft == null)
        {
            draft = new CourseQuizDraft { CourseId = form.CourseId };
            await drafts.AddAsync(draft, cancellationToken);
        }

        draft.Write(form.Topic, form.Questions);
        await _unitOfWork.Complete(cancellationToken);
        return true;
    }
}
