namespace AdminDashboard.Options;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int LoginPermitLimit { get; set; } = 5;
    public int LoginWindowMinutes { get; set; } = 1;
}
