using ZadElealm.Core.Models;

namespace ZadElealm.Core.Specifications.Notification
{
    public class UserNotificationSpecification : BaseSpecification<UserNotification>
    {
        public UserNotificationSpecification(string userId, int notificationId)
            : base(un => un.AppUserId == userId && un.NotificationId == notificationId)
        {
            Includes.Add(un => un.Notification);
        }

        public UserNotificationSpecification(string userId)
           : base(un => un.AppUserId == userId)
        {
            Includes.Add(un => un.Notification);
            AddOrderByDescending(un => un.Notification.CreatedAt);
        }
    }
}
