using Microsoft.Extensions.Caching.Memory;
using ZadElealm.Apis.Commands.FavoriteCommand;
using ZadElealm.Apis.Dtos;
using ZadElealm.Apis.Dtos.DtosCourse;
using ZadElealm.Apis.Mappers;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Favorite;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications;
using ZadElealm.Core.Specifications.Favorite;
using ZadElealm.Repository.Repositories;

namespace ZadElealm.Apis.Handlers.FavoriteHandlers
{
    public class GetFavoriteCoursesQueryHandler : BaseQueryHandler<GetFavoriteCoursesQuery, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetFavoriteCoursesQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public override async Task<ApiResponse> Handle(GetFavoriteCoursesQuery request, CancellationToken cancellationToken)
        {
            var spec = new FavoriteSpecification(request.UserId);
            var favoriteCourses = await _unitOfWork.Repository<Favorite>()
                .GetAllWithSpecNoTrackingAsync(spec, cancellationToken);

            var mappedCourses = favoriteCourses.Select(e => e.Course).ToDtos();

            var response = new AllFavoriteCoursesData()
            {
                Courses = mappedCourses,
                AllFavoriteCourses = favoriteCourses.Count()
            };

            return new ApiDataResponse(
                200,
                response,
                favoriteCourses.Any() ? "تم جلب الدورات المفضلة بنجاح" : "لا توجد دورات مفضلة");
        }
    }
}
