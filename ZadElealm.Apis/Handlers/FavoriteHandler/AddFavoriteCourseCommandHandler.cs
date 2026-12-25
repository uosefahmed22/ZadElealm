using ZadElealm.Apis.Commands.FavoriteCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Favorite;

namespace ZadElealm.Apis.Handlers.FavoriteHandler
{
    public class AddFavoriteCourseCommandHandler : BaseCommandHandler<AddFavoriteCourseCommand, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;
        public AddFavoriteCourseCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public override async Task<ApiResponse> Handle(AddFavoriteCourseCommand request, CancellationToken cancellationToken)
        {
            var course = await _unitOfWork.Repository<Core.Models.Course>()
                .GetEntityAsync(request.CourseId);
            if (course == null)
                return new ApiResponse(404, "الدورة غير موجودة");

            var existingFavorite = await _unitOfWork.Repository<Favorite>()
                .GetEntityWithSpecAsync(new FavoriteSpecification(request.AppUserId, request.CourseId));

            if (existingFavorite != null)
                return new ApiResponse(400, "الدورة موجودة بالفعل في المفضلة");

            var favorite = new Favorite
            {
                AppUserId = request.AppUserId,
                CourseId = request.CourseId,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<Favorite>().AddAsync(favorite);
            await _unitOfWork.Complete();

            return new ApiResponse(200, "تمت إضافة الدورة إلى المفضلة بنجاح");
        }
    }
}
