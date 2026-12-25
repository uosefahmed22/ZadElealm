namespace ZadElealm.Core.Options;

public sealed class CloudinaryOptions
{
    public const string SectionName = "CloudinarySetting";

    public string? CloudName { get; set; }
    public string? ApiKey { get; set; }
    public string? ApiSecret { get; set; }
}
