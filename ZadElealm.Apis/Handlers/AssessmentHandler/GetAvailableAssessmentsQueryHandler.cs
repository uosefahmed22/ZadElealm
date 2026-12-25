using ZadElealm.Apis.Quaries.AssessmentQueries;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AssessmentHandler;

public sealed class GetAvailableAssessmentsQueryHandler : BaseQueryHandler<GetAvailableAssessmentsQuery, ApiResponse>
{
    private readonly IAssessmentService _assessmentService;

    public GetAvailableAssessmentsQueryHandler(IAssessmentService assessmentService)
    {
        _assessmentService = assessmentService;
    }

    public override async Task<ApiResponse> Handle(
        GetAvailableAssessmentsQuery request,
        CancellationToken cancellationToken)
        => await _assessmentService.GetAvailableAssessmentsAsync(request.UserId, cancellationToken);
}
