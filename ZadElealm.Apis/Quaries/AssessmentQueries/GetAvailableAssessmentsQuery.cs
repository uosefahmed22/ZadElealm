using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.AssessmentQueries;

public sealed class GetAvailableAssessmentsQuery : BaseQuery<ApiResponse>
{
    public string UserId { get; }

    public GetAvailableAssessmentsQuery(string userId)
    {
        UserId = userId;
    }
}
