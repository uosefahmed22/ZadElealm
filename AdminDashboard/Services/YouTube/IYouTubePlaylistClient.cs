namespace AdminDashboard.Services.YouTube;

/// <summary>Reads playlists from YouTube, so importing a course does not depend on HTTP or JSON.</summary>
public interface IYouTubePlaylistClient
{
    /// <summary>Returns null when the playlist does not exist or YouTube keeps failing.</summary>
    Task<YouTubePlaylist?> GetPlaylistAsync(string playlistId);

    /// <summary>
    /// Returns the readable videos in playlist order. Unreadable videos are skipped, and a failing
    /// page ends the list with whatever was read before it.
    /// </summary>
    Task<IReadOnlyList<YouTubeVideo>> GetVideosAsync(string playlistId);
}

public sealed record YouTubePlaylist(
    string? Title,
    string? Description,
    string? ChannelTitle,
    string? ThumbnailUrl);

public sealed record YouTubeVideo(
    string Id,
    string? Title,
    string? Description,
    string? ThumbnailUrl,
    TimeSpan Duration);
