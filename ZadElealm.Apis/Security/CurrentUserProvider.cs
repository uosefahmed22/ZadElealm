using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Security;

/// <summary>
/// The single place that turns the signed-in principal into its account.
/// The account is found by its id, which never changes: an email can move to somebody else while a token
/// that still carries it is valid.
/// Returns null when the token has no account or the account is gone; each endpoint decides its own answer.
/// </summary>
public sealed class CurrentUserProvider
{
    private readonly UserManager<AppUser> _userManager;

    public CurrentUserProvider(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<AppUser?> FindAsync(ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrWhiteSpace(userId)
            ? null
            : await _userManager.FindByIdAsync(userId);
    }
}
