using ZadElealm.Apis.Quaries.AssessmentQueries;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AssessmentHandler;

public sealed class GetAssessmentQueryHandler : BaseQueryHandler<GetAssessmentQuery, ApiResponse>
{
    private readonly IAssessmentService _assessmentService;

    public GetAssessmentQueryHandler(IAssessmentService assessmentService)
    {
        _assessmentService = assessmentService;
    }

    public override async Task<ApiResponse> Handle(
        GetAssessmentQuery request,
        CancellationToken cancellationToken)
        => await _assessmentService.GetAssessmentAsync(request.UserId, request.AssessmentId);
}
