using ZadElealm.Apis.Dtos;

namespace ZadElealm.Apis.Quaries.UserRankquery
{
    public class GetTopRankedUsersQuery : BaseQuery<List<UserRankDto>>
    {
        public int Skip { get; set; }
        public int Take { get; set; } = 10;
    }
}
