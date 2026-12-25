using System.Security.Claims;
using AdminDashboard.Options;
using Microsoft.Extensions.Options;

namespace AdminDashboard.Services;

/// <summary>The only place that decides whether someone is the primary admin.</summary>
public sealed class PrimaryAdminPolicy
{
    private readonly string _primaryAdminEmail;

    public PrimaryAdminPolicy(IOptionsSnapshot<AdminSettings> adminSettings)
        => _primaryAdminEmail = adminSettings.Value.PrimaryAdminEmail;

    /// <summary>Compares the email in the login cookie with the configured one, ignoring case.</summary>
    public bool IsPrimaryAdmin(ClaimsPrincipal user)
        => !string.IsNullOrWhiteSpace(_primaryAdminEmail) &&
           string.Equals(
               user.FindFirstValue(ClaimTypes.Email),
               _primaryAdminEmail,
               StringComparison.OrdinalIgnoreCase);
}
