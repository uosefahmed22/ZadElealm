using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.UserRankquery
{
    public sealed class GetRankDashboardQuery : BaseQuery<ApiDataResponse>
    {
        public string UserId { get; init; } = string.Empty;
        public int Take { get; init; } = 10;
    }
}
