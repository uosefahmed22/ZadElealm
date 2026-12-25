using ZadElealm.Apis.Mappers;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Notification;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Notification;

namespace ZadElealm.Apis.Handlers.NotificationHandler
{
    public class GetNotificationByIdQueryHandler : BaseQueryHandler<GetNotificationByIdQuery, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetNotificationByIdQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public override async Task<ApiResponse> Handle(GetNotificationByIdQuery request, CancellationToken cancellationToken)
        {
            var spec = new UserNotificationSpecification(request.UserId, request.NotificationId);
            var userNotification = await _unitOfWork.Repository<UserNotification>()
                .GetEntityWithSpecNoTrackingAsync(spec, cancellationToken);

            if (userNotification == null)
                return new ApiResponse(404, "الإشعار غير موجود");

            return new ApiDataResponse(200, userNotification.ToDto());
        }
    }
}