using System.Net;
using System.Xml;
using AdminDashboard.Options;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;

namespace AdminDashboard.Services.YouTube;

public sealed class YouTubePlaylistClient : IYouTubePlaylistClient
{
    private const string ApiBaseUrl = "https://www.googleapis.com/youtube/v3";
    private const int MaxRetries = 3;
    private const int MaxResultsPerPage = 50;

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    // A snapshot, so a key changed in appsettings.json is picked up without a restart.
    public YouTubePlaylistClient(HttpClient httpClient, IOptionsSnapshot<YouTubeOptions> options)
    {
        _httpClient = httpClient;
        _apiKey = options.Value.ApiKey;
    }

    public async Task<YouTubePlaylist?> GetPlaylistAsync(string playlistId)
    {
        var url = $"{ApiBaseUrl}/playlists?part=snippet&id={Uri.EscapeDataString(playlistId)}&key={_apiKey}";

        for (var attempt = 0; attempt < MaxRetries; attempt++)
        {
            try
            {
                using var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    continue;

                var json = JObject.Parse(await response.Content.ReadAsStringAsync());
                if (json["items"] is not JArray items || !items.Any())
                    return null;

                var snippet = items[0]["snippet"];
                if (snippet == null)
                    return null;

                return new YouTubePlaylist(
                    snippet["title"]?.ToString(),
                    snippet["description"]?.ToString(),
                    snippet["channelTitle"]?.ToString(),
                    GetThumbnailUrl(snippet));
            }
            catch (Exception)
            {
                if (attempt == MaxRetries - 1)
                    return null;

                await Task.Delay(1000 * (attempt + 1));
            }
        }

        return null;
    }

    public async Task<IReadOnlyList<YouTubeVideo>?> GetVideosAsync(string playlistId)
    {
        var videos = new List<YouTubeVideo>();
        string? nextPageToken = "";

        do
        {
            try
            {
                var url = $"{ApiBaseUrl}/playlistItems?part=snippet&maxResults={MaxResultsPerPage}&playlistId={Uri.EscapeDataString(playlistId)}&key={_apiKey}&pageToken={nextPageToken}";
                using var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    return null;

                var json = JObject.Parse(await response.Content.ReadAsStringAsync());
                foreach (var item in json["items"]!)
                {
                    var video = await ReadVideoAsync(item);
                    if (video != null)
                        videos.Add(video);
                }

                nextPageToken = json["nextPageToken"]?.ToString();
            }
            catch (Exception)
            {
                return null;
            }
        } while (!string.IsNullOrEmpty(nextPageToken));

        return videos;
    }

    private async Task<YouTubeVideo?> ReadVideoAsync(JToken item)
    {
        try
        {
            var snippet = item["snippet"]!;
            var videoId = snippet["resourceId"]?["videoId"]?.ToString();
            if (string.IsNullOrEmpty(videoId))
                return null;

            var url = $"{ApiBaseUrl}/videos?part=contentDetails&id={videoId}&key={_apiKey}";
            using var response = await _httpClient.GetAsync(url);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            var json = JObject.Parse(await response.Content.ReadAsStringAsync());
            var isoDuration = json["items"]?[0]?["contentDetails"]?["duration"]?.ToString();
            var duration = string.IsNullOrEmpty(isoDuration) ? TimeSpan.Zero : XmlConvert.ToTimeSpan(isoDuration);

            // Live or upcoming broadcasts have no length, so a student could never finish them.
            if (duration <= TimeSpan.Zero)
                return null;

            return new YouTubeVideo(
                videoId,
                snippet["title"]?.ToString(),
                snippet["description"]?.ToString(),
                GetThumbnailUrl(snippet),
                duration);
        }
        catch (Exception exception) when (exception is not (HttpRequestException or OperationCanceledException))
        {
            return null;
        }
    }

    private static string? GetThumbnailUrl(JToken snippet)
        => snippet["thumbnails"]?["high"]?["url"]?.ToString();
}
