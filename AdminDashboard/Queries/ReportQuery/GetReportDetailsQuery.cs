using AdminDashboard.Dto;
using MediatR;

namespace AdminDashboard.Queries.ReportQuery
{
    /// <summary>Returns null when the report does not exist.</summary>
    public class GetReportDetailsQuery : IRequest<DashboardReportDto?>
    {
        public int Id { get; set; }
    }
}
