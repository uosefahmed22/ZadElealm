using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using ZadElealm.Apis.Helpers;
using ZadElealm.Core.Options;

namespace ZadElealm.Apis.Accounts;

/// <summary>
/// Owns the format of the email-confirmation link, so writing and reading it cannot drift apart.
/// </summary>
public sealed class ConfirmationLinkFactory
{
    private readonly AppUrlOptions _urls;

    public ConfirmationLinkFactory(IOptions<AppUrlOptions> urls)
    {
        _urls = urls.Value;
    }

    public string Create(string token, string userId)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(userId))
            return string.Empty;

        var encodedToken = Convert.ToBase64String(Encoding.UTF8.GetBytes(token));
        var encodedUserId = WebUtility.UrlEncode(userId);

        return AuthUrlBuilder.BuildConfirmEmailUrl(_urls.BaseUrl, encodedUserId, encodedToken);
    }

    /// <returns><c>false</c> when the link was cut or changed on its way, so it carries no token.</returns>
    public static bool TryDecodeToken(string encodedToken, out string token)
    {
        var decoded = new byte[encodedToken.Length];
        var isEncoded = Convert.TryFromBase64String(encodedToken, decoded, out var length);

        token = isEncoded ? Encoding.UTF8.GetString(decoded, 0, length) : string.Empty;
        return isEncoded;
    }
}
