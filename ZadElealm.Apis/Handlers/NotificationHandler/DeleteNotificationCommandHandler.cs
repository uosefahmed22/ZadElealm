using ZadElealm.Apis.Commands.NotificationCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Notification;

namespace ZadElealm.Apis.Handlers.NotificationHandler
{
    public class DeleteNotificationCommandHandler : BaseCommandHandler<DeleteNotificationCommand, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;
        public DeleteNotificationCommandHandler(
            IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public override async Task<ApiResponse> Handle(DeleteNotificationCommand request, CancellationToken cancellationToken)
        {
            var spec = new UserNotificationSpecification(request.UserId, request.NotificationId);
            var notification = await _unitOfWork.Repository<UserNotification>()
                .GetEntityWithSpecAsync(spec);

            if (notification == null)
                return new ApiResponse(404, "الإشعار غير موجود");

            notification.IsDeleted = true;
            await _unitOfWork.Complete();

            return new ApiResponse(200, "تم حذف الإشعار بنجاح");
        }
    }
}