using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.NotificationCommands
{
    public class MarkAllNotificationsAsReadCommand : BaseCommand<ApiResponse>
    {
        public string UserId { get; }

        public MarkAllNotificationsAsReadCommand(string userId)
        {
            UserId = userId;
        }
    }
}