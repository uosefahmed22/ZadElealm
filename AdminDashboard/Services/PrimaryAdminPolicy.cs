using System.Security.Claims;
using AdminDashboard.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Services;

/// <summary>The only place that decides whether someone is the primary admin.</summary>
/// <remarks>
/// The two checks give different answers today and are kept apart on purpose. Merging them would change
/// who can open the role pages.
/// </remarks>
public sealed class PrimaryAdminPolicy
{
    private readonly UserManager<AppUser> _userManager;
    private readonly string _primaryAdminEmail;

    public PrimaryAdminPolicy(UserManager<AppUser> userManager, IOptionsSnapshot<AdminSettings> adminSettings)
    {
        _userManager = userManager;
        _primaryAdminEmail = adminSettings.Value.PrimaryAdminEmail;
    }

    /// <summary>Admin and user pages: compares the email in the login cookie, ignoring case.</summary>
    public bool IsPrimaryAdmin(ClaimsPrincipal user)
        => !string.IsNullOrWhiteSpace(_primaryAdminEmail) &&
           string.Equals(
               user.FindFirstValue(ClaimTypes.Email),
               _primaryAdminEmail,
               StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Role pages: loads the signed-in account and compares its email exactly. The login cookie has no
    /// account id, so no account is found and the answer is currently always false.
    /// </summary>
    public async Task<bool> IsPrimaryAdminAccountAsync(ClaimsPrincipal user)
    {
        var account = await _userManager.GetUserAsync(user);
        return account != null && account.Email == _primaryAdminEmail;
    }
}
