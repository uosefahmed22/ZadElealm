using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.ReviewCommands
{
    public class DeleteReplyreviewCommand : BaseCommand<ApiResponse>
    {
        public int ReplyId { get; set; }
        public string UserId { get; set; }
        public DeleteReplyreviewCommand(int replyId, string userId)
        {
            ReplyId = replyId;
            UserId = userId;
        }
    }
}
