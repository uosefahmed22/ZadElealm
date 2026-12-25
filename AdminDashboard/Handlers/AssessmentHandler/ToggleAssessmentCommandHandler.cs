using AdminDashboard.Commands.AssessmentCommand;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;

namespace AdminDashboard.Handlers.AssessmentHandler;

public sealed class ToggleAssessmentCommandHandler : IRequestHandler<ToggleAssessmentCommand, bool?>
{
    private readonly IUnitOfWork _unitOfWork;

    public ToggleAssessmentCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool?> Handle(ToggleAssessmentCommand request, CancellationToken cancellationToken)
    {
        var assessment = await _unitOfWork.Repository<Assessment>().GetEntityAsync(request.Id, cancellationToken);
        if (assessment == null)
            return null;

        assessment.IsActive = !assessment.IsActive;
        _unitOfWork.Repository<Assessment>().Update(assessment);
        await _unitOfWork.Complete(cancellationToken);

        return assessment.IsActive;
    }
}
