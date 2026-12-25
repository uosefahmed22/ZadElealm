using ZadElealm.Apis.Commands.UserRankCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.UserRankHandler
{
    public class CalculateUserPointsCommandHandler : BaseCommandHandler<CalculateUserPointsCommand, ApiDataResponse>
    {
        private readonly IUserRankCalculator _rankCalculator;

        public CalculateUserPointsCommandHandler(IUserRankCalculator rankCalculator)
        {
            _rankCalculator = rankCalculator;
        }

        public override async Task<ApiDataResponse> Handle(CalculateUserPointsCommand request, CancellationToken cancellationToken)
        {
            var points = await _rankCalculator.CalculatePoints(request.UserId);

            return new ApiDataResponse(200, points, "User points calculated");
        }
    }
}
