namespace AdminDashboard.Options;

public sealed class CloudinaryOptions
{
    public const string SectionName = "CloudinarySetting";

    public string CloudName { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
}
