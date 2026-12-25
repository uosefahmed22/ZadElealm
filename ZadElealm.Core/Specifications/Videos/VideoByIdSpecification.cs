using ZadElealm.Core.Models;

namespace ZadElealm.Core.Specifications.Videos
{
    public class VideoByIdSpecification : BaseSpecification<Video>
    {
        public VideoByIdSpecification(int videoId)
            : base(v => v.Id == videoId)
        {
            Includes.Add(v => v.Course);
        }
    }
}
