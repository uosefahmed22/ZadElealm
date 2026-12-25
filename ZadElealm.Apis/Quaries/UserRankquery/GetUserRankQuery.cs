using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.UserRankquery
{
    public class GetUserRankQuery : BaseQuery<ApiDataResponse>
    {
        public string UserId { get; set; }
    }

}
