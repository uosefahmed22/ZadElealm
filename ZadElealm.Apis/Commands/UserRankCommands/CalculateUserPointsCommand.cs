using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.UserRankCommands
{
    public class CalculateUserPointsCommand : BaseCommand<ApiDataResponse>
    {
        public string UserId { get; set; }
    }
}
