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

    public static string DecodeToken(string encodedToken)
        => Encoding.UTF8.GetString(Convert.FromBase64String(encodedToken));
}
