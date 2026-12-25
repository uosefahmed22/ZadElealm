using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Core.Models
{
    public class UserNotification : BaseEntity
    {
        public string AppUserId { get; set; }
        public AppUser User { get; set; }
        public int NotificationId { get; set; }
        public Notification Notification { get; set; }
        public bool IsRead { get; set; }
    }
}
