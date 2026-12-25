using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Core.Models
{
    public class ReplyLike : BaseEntity
    {
        public int ReplyId { get; set; }
        public Reply Reply { get; set; }
        public string AppUserId { get; set; }
        public AppUser User { get; set; }
    }
}
