using AdminDashboard.Dto;
using AdminDashboard.Mappers;
using AdminDashboard.Queries.ReportQuery;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;

namespace AdminDashboard.Handlers.ReportHandler
{
    public class GetReportDetailsQueryHandler : IRequestHandler<GetReportDetailsQuery, DashboardReportDto?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetReportDetailsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<DashboardReportDto?> Handle(GetReportDetailsQuery request, CancellationToken cancellationToken)
        {
            var report = await _unitOfWork.Repository<Report>().GetEntityWithNoTrackingAsync(request.Id);
            return report?.ToDashboardDto();
        }
    }
}
