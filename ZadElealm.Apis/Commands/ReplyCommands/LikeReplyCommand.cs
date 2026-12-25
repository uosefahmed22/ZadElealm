using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.ReplyCommands
{
    public class LikeReplyCommand : BaseCommand<ApiResponse>
    {
        public int ReplyId { get; set; }
        public string AppUserId { get; set; }
        public LikeReplyCommand(int replyId, string appUserId)
        {
            ReplyId = replyId;
            AppUserId = appUserId;
        }
    }
}
