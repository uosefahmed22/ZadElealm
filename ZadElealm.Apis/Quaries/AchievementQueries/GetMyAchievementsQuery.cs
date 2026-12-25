using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.AchievementQueries;

public sealed class GetMyAchievementsQuery : BaseQuery<ApiResponse>
{
    public string UserId { get; }

    public GetMyAchievementsQuery(string userId)
    {
        UserId = userId;
    }
}
