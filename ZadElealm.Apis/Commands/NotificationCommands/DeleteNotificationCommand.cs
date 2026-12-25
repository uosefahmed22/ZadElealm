using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.NotificationCommands
{
    public class DeleteNotificationCommand : BaseCommand<ApiResponse>
    {
        public string UserId { get; }
        public int NotificationId { get; }

        public DeleteNotificationCommand(string userId, int notificationId)
        {
            UserId = userId;
            NotificationId = notificationId;
        }
    }
}
