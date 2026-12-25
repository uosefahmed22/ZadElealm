using ZadElealm.Apis.Commands.AssessmentCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AssessmentHandler;

public sealed class SubmitAssessmentCommandHandler : BaseCommandHandler<SubmitAssessmentCommand, ApiResponse>
{
    private readonly IAssessmentService _assessmentService;

    public SubmitAssessmentCommandHandler(IAssessmentService assessmentService)
    {
        _assessmentService = assessmentService;
    }

    public override async Task<ApiResponse> Handle(
        SubmitAssessmentCommand request,
        CancellationToken cancellationToken)
        => await _assessmentService.SubmitAssessmentAsync(
            request.UserId,
            request.AssessmentId,
            request.Submission);
}
