using AdminDashboard.Dto;
using MediatR;

namespace AdminDashboard.Queries.ReportQuery
{
    public class GetAllReportsQuery : IRequest<IReadOnlyList<DashboardReportDto>>
    {
    }
}
