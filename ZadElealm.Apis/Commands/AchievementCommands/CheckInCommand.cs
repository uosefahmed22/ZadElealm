using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AchievementCommands;

public sealed class CheckInCommand : BaseCommand<ApiResponse>
{
    public string UserId { get; }

    public CheckInCommand(string userId)
    {
        UserId = userId;
    }
}
