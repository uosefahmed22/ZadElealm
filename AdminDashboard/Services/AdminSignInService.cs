using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Services;

/// <summary>Writes, checks and clears the dashboard login cookie.</summary>
public sealed class AdminSignInService
{
    private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    private const string SecurityStampClaim = "AspNet.Identity.SecurityStamp";

    private readonly UserManager<AppUser> _userManager;

    public AdminSignInService(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task SignInAsync(HttpContext httpContext, AppUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(SecurityStampClaim, user.SecurityStamp ?? string.Empty)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        await httpContext.SignInAsync(Scheme, new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme)));
    }

    /// <summary>
    /// Runs on every request. The cookie alone would keep a dismissed admin inside until it expires, and
    /// using the dashboard keeps renewing it.
    /// </summary>
    public async Task EndSessionUnlessStillAdminAsync(CookieValidatePrincipalContext context)
    {
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = id == null ? null : await _userManager.FindByIdAsync(id);
        if (user is { IsDeleted: false } &&
            context.Principal!.FindFirstValue(SecurityStampClaim) == (user.SecurityStamp ?? string.Empty) &&
            await _userManager.IsInRoleAsync(user, "Admin"))
            return;

        context.RejectPrincipal();
        await SignOutAsync(context.HttpContext);
    }

    public Task SignOutAsync(HttpContext httpContext) => httpContext.SignOutAsync(Scheme);
}
