using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.UserRankCommand
{
    public class CalculateUserPointsCommand : BaseCommand<ApiDataResponse>
    {
        public string UserId { get; set; }
    }
}
