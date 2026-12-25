using System.Web;

namespace AdminDashboard.Services.YouTube;

public static class YouTubePlaylistUrl
{
    /// <summary>Reads the "list" value from a playlist link, or null when the link has none.</summary>
    public static string? GetPlaylistId(string? url)
    {
        if (string.IsNullOrEmpty(url))
            return null;

        try
        {
            return HttpUtility.ParseQueryString(new Uri(url).Query)["list"];
        }
        catch
        {
            return null;
        }
    }
}
