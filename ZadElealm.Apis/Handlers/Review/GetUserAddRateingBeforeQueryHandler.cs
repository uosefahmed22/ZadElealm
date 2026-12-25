using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Review;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Rating;

namespace ZadElealm.Apis.Handlers.Review
{
    public class GetUserAddRateingBeforeQueryHandler : BaseQueryHandler<GetUserAddRateingBeforeQuery, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetUserAddRateingBeforeQueryHandler(
            IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public override async Task<bool> Handle(GetUserAddRateingBeforeQuery request, CancellationToken cancellationToken)
        {
            var spec = new RatingSpecification(request.UserId, request.CourseId);
            var rating = await _unitOfWork.Repository<Core.Models.Rating>()
                .GetEntityWithSpecNoTrackingAsync(spec, cancellationToken);

            if (rating != null)
                return false;

            return true;
        }
    }
}