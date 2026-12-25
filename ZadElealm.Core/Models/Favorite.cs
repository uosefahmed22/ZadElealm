using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Core.Models
{
    public class Favorite : BaseEntity
    {
        public int CourseId { get; set; }
        public Course Course { get; set; }
        public string AppUserId { get; set; }
        public AppUser AppUser { get; set; }
    }
}
