namespace ZadElealm.Core.Specifications.Videos
{
    public class VideoProgressWithSpec : BaseSpecification<Models.VideoProgress>
    {
        public VideoProgressWithSpec(string userId, int courseId)
            : base(x => x.UserId == userId && x.Video.CourseId == courseId)
        {
            Includes.Add(p => p.Video);
        }
    }
}