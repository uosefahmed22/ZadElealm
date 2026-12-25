using ZadElealm.Apis.Commands;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Queries.ReportQuery
{
    public class GetReportDetailsQuery : BaseCommand<ApiDataResponse>
    {
        public int Id { get; set; }
    }

}
