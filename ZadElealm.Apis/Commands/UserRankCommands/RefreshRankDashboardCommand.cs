using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.UserRankCommands
{
    /// <summary>Recalculates and saves the student's points, then returns the leaderboard built from them.</summary>
    public sealed class RefreshRankDashboardCommand : BaseCommand<ApiDataResponse>
    {
        public string UserId { get; init; } = string.Empty;
        public int Take { get; init; } = 10;
    }
}
