namespace ZadElealm.Core.Options;

/// <summary>
/// Public addresses used in links sent to students. Bound from the configuration root.
/// </summary>
public sealed class AppUrlOptions
{
    public string BaseUrl { get; set; } = "https://zadelealm.runasp.net";
    public string FrontendBaseUrl { get; set; } = "https://zadelealm-zadelealmangular.vercel.app";
}
