using ZadElealm.Core.Models;

namespace ZadElealm.Core.Specifications.Videos
{
    public class VideoProgressSpecification : BaseSpecification<VideoProgress>
    {
        public VideoProgressSpecification(string userId, int videoId)
            : base(p => p.UserId == userId && p.VideoId == videoId)
        {
            Includes.Add(p => p.Video);
            Includes.Add(p => p.Course);
            Includes.Add(p => p.User);
        }
    }
}
