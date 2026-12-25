using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Core.Models
{
    public class Progress : BaseEntity
    {
        public int Score { get; set; }
        public bool IsCompleted { get; set; }
        public int QuizId { get; set; }
        public string AppUserId { get; set; }
        public Quiz Quiz { get; set; }
        public AppUser AppUser { get; set; }
    }
}
