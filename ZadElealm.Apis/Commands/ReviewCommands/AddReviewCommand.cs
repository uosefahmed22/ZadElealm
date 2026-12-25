using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.ReviewCommands
{
    public class AddReviewCommand : BaseCommand<ApiResponse>
    {
        public string ReviewText { get; }
        public int CourseId { get; }
        public string UserId { get; }

        public AddReviewCommand(string reviewText, int courseId, string userId)
        {
            ReviewText = reviewText;
            CourseId = courseId;
            UserId = userId;
        }
    }
}
