namespace AdminDashboard.Options;

public sealed class AdminSettings
{
    public const string SectionName = "AdminSettings";

    public string PrimaryAdminEmail { get; set; } = string.Empty;
    public int MaxAdminCount { get; set; } = 10;
}
