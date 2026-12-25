using AdminDashboard.Queries.ReportQuery;
using ZadElealm.Apis.Mappers;
using ZadElealm.Apis.Dtos;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Handlers;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;

namespace AdminDashboard.Handlers.ReportHandler
{
    public class GetAllReportsQueryHandler : BaseCommandHandler<GetAllReportsQuery, ApiDataResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetAllReportsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public override async Task<ApiDataResponse> Handle(GetAllReportsQuery request, CancellationToken cancellationToken)
        {
            var getAllReports = await _unitOfWork.Repository<Report>().GetAllAsync();
            var mappedReports = getAllReports.ToDtos();
            return new ApiDataResponse(200, mappedReports);
        }
    }
}
