namespace AdminDashboard.Dto
{
    public class DashboardReportDto
    {
        public int Id { get; set; }
        public string TitleOfTheIssue { get; set; }
        public string Description { get; set; }
        public string reportTypes { get; set; }
        public string? AdminResponse { get; set; }
        public bool IsSolved { get; set; }
    }
}
