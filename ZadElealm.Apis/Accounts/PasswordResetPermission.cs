using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace ZadElealm.Apis.Accounts;

/// <summary>
/// Remembers for a short while that someone proved they own an email, so they may choose a new password.
/// The proof is a token only they receive: knowing the email alone opens nothing.
/// Only the forgotten-password flow grants it; a code used for anything else must not.
/// </summary>
public sealed class PasswordResetPermission
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;

    public PasswordResetPermission(IMemoryCache cache)
    {
        _cache = cache;
    }

    /// <returns>The token that must come back with the new password.</returns>
    public string Grant(string email)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _cache.Set(KeyFor(email), token, Lifetime);
        return token;
    }

    public bool IsGranted(string email, string? token)
        => !string.IsNullOrEmpty(token) &&
           _cache.TryGetValue(KeyFor(email), out string? granted) &&
           CryptographicOperations.FixedTimeEquals(
               Encoding.UTF8.GetBytes(granted!),
               Encoding.UTF8.GetBytes(token));

    public void Revoke(string email) => _cache.Remove(KeyFor(email));

    private static string KeyFor(string email)
        => $"password-reset-permission:{email.Trim().ToUpperInvariant()}";
}
