using AdminDashboard.Dto;
using AdminDashboard.Mappers;
using AdminDashboard.Queries.ReportQuery;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;

namespace AdminDashboard.Handlers.ReportHandler
{
    public class GetAllReportsQueryHandler : IRequestHandler<GetAllReportsQuery, IReadOnlyList<DashboardReportDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetAllReportsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<DashboardReportDto>> Handle(GetAllReportsQuery request, CancellationToken cancellationToken)
        {
            var reports = await _unitOfWork.Repository<Report>().GetAllWithNoTrackingAsync();
            return reports.Select(report => report.ToDashboardDto()).ToList();
        }
    }
}
