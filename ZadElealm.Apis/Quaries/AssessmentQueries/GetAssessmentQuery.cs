using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.AssessmentQueries;

public sealed class GetAssessmentQuery : BaseQuery<ApiResponse>
{
    public string UserId { get; }
    public int AssessmentId { get; }

    public GetAssessmentQuery(string userId, int assessmentId)
    {
        UserId = userId;
        AssessmentId = assessmentId;
    }
}
