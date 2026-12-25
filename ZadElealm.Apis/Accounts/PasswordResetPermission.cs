using Microsoft.Extensions.Caching.Memory;

namespace ZadElealm.Apis.Accounts;

/// <summary>
/// Remembers for a short while that someone proved they own an email, so they may choose a new password.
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

    public void Grant(string email) => _cache.Set(KeyFor(email), true, Lifetime);

    public bool IsGranted(string email) => _cache.TryGetValue(KeyFor(email), out _);

    public void Revoke(string email) => _cache.Remove(KeyFor(email));

    private static string KeyFor(string email) => $"password-reset-permission:{email}";
}
