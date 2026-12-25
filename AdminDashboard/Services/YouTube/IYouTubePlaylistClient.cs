namespace AdminDashboard.Services.YouTube;

/// <summary>Reads playlists from YouTube, so importing a course does not depend on HTTP or JSON.</summary>
public interface IYouTubePlaylistClient
{
    /// <summary>Returns null when the playlist does not exist or YouTube keeps failing.</summary>
    Task<YouTubePlaylist?> GetPlaylistAsync(string playlistId);

    /// <summary>
    /// Returns the playable videos in playlist order. Private, removed and not yet broadcast videos are
    /// skipped. Returns null when YouTube fails part way, so half a playlist never passes for a whole one.
    /// </summary>
    Task<IReadOnlyList<YouTubeVideo>?> GetVideosAsync(string playlistId);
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
