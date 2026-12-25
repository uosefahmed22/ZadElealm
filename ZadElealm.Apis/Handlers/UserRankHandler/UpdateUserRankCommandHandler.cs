using ZadElealm.Apis.Commands.UserRankCommands;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.UserRankHandler
{
    public class UpdateUserRankCommandHandler : BaseCommandHandler<UpdateUserRankCommand, bool>
    {
        private readonly IUserRankCalculator _rankCalculator;

        public UpdateUserRankCommandHandler(IUserRankCalculator rankCalculator)
        {
            _rankCalculator = rankCalculator;
        }

        public override async Task<bool> Handle(UpdateUserRankCommand request, CancellationToken cancellationToken)
        {
            await _rankCalculator.CalculatePoints(request.UserId);
            return true;
        }
    }
}
