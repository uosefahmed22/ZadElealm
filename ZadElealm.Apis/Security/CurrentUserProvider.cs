using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Security;

/// <summary>
/// The single place that turns the signed-in principal into its account.
/// Returns null when the token has no email or the account is gone; each endpoint decides its own answer.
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
        var email = principal.FindFirstValue(ClaimTypes.Email);
        return string.IsNullOrWhiteSpace(email)
            ? null
            : await _userManager.FindByEmailAsync(email);
    }
}
