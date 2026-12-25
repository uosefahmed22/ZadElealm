using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.UserRankquery;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.UserRank;
using ZadElealm.Service.Mappers;

namespace ZadElealm.Apis.Handlers.UserRankHandler
{
    public class GetUserRankQueryHandler : BaseQueryHandler<GetUserRankQuery, ApiDataResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetUserRankQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public override async Task<ApiDataResponse> Handle(GetUserRankQuery request, CancellationToken cancellationToken)
        {
            var spec = new UserRankWithUserSpecification(request.UserId);
            var userRank = await _unitOfWork.Repository<UserRank>()
                .GetEntityWithSpecNoTrackingAsync(spec, cancellationToken);

            if (userRank == null)
            {
                return new ApiDataResponse(200, message: "المستخدم ليس لديه تصنيف حاليًا");
            }

            var userrankdto = userRank.ToDto();

            return new ApiDataResponse(200, userrankdto, "تم العثور على تصنيف المستخدم");
        }
    }
}