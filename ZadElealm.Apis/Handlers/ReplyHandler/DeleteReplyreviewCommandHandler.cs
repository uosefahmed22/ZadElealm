using ZadElealm.Apis.Commands.ReviewCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Repositories;

namespace ZadElealm.Apis.Handlers.ReplyHandler
{
    public class DeleteReplyreviewCommandHandler : BaseCommandHandler<DeleteReplyreviewCommand, ApiResponse>
    {

        private readonly IUnitOfWork _unitOfWork;
        public DeleteReplyreviewCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public override async Task<ApiResponse> Handle(DeleteReplyreviewCommand request, CancellationToken cancellationToken)
        {
            var existingReply = await _unitOfWork.Repository<Core.Models.Reply>()
                .GetEntityAsync(request.ReplyId);

            if (existingReply == null)
            {
                return new ApiResponse(404, "الرد غير موجود");
            }

            if (existingReply.AppUserId != request.UserId)
            {
                return new ApiResponse(403, "لا يمكنك حذف هذا الرد");
            }

            _unitOfWork.Repository<Core.Models.Reply>().Delete(existingReply);
            await _unitOfWork.Complete();
            return new ApiResponse(200, "تم حذف الرد بنجاح");
        }
    }
}
