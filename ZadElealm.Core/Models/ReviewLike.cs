using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Core.Models
{
    public class ReviewLike : BaseEntity
    {
        public int ReviewId { get; set; }
        public Review Review { get; set; }
        public string AppUserId { get; set; }
        public AppUser User { get; set; }
    }
}
