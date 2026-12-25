using ZadElealm.Apis.Commands.AchievementCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AchievementHandler;

public sealed class CheckInCommandHandler : BaseCommandHandler<CheckInCommand, ApiResponse>
{
    private readonly IAchievementService _achievementService;

    public CheckInCommandHandler(IAchievementService achievementService)
    {
        _achievementService = achievementService;
    }

    public override async Task<ApiResponse> Handle(
        CheckInCommand request,
        CancellationToken cancellationToken)
        => new ApiDataResponse(
            200,
            await _achievementService.CheckInAsync(request.UserId, cancellationToken));
}
