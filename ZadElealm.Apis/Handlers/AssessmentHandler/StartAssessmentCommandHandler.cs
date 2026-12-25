using ZadElealm.Apis.Commands.AssessmentCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AssessmentHandler;

public sealed class StartAssessmentCommandHandler : BaseCommandHandler<StartAssessmentCommand, ApiResponse>
{
    private readonly IAssessmentService _assessmentService;

    public StartAssessmentCommandHandler(IAssessmentService assessmentService)
    {
        _assessmentService = assessmentService;
    }

    public override async Task<ApiResponse> Handle(
        StartAssessmentCommand request,
        CancellationToken cancellationToken)
        => await _assessmentService.GetAssessmentAsync(request.UserId, request.AssessmentId);
}
