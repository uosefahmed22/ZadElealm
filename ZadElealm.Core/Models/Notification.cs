using ZadElealm.Core.Enums;

namespace ZadElealm.Core.Models
{
    public class Notification : BaseEntity
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public NotificationType Type { get; set; }
        public string? ImageUrl { get; set; }
        public ICollection<UserNotification> UserNotifications { get; set; }
    }
}
