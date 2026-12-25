using AdminDashboard.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ZadElealm.Core.Localization;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Services;

/// <summary>How many admins the platform may have, whichever page adds them.</summary>
public sealed class AdminLimit
{
    private readonly UserManager<AppUser> _userManager;
    private readonly int _maxAdminCount;

    public AdminLimit(UserManager<AppUser> userManager, IOptionsSnapshot<AdminSettings> adminSettings)
    {
        _userManager = userManager;
        _maxAdminCount = adminSettings.Value.MaxAdminCount;
    }

    public string Message => $"وصل عدد المسؤولين إلى الحد الأقصى وهو {ArabicNumerals.Format(_maxAdminCount)}.";

    public async Task<bool> IsReachedAsync()
        => (await _userManager.GetUsersInRoleAsync("Admin")).Count >= _maxAdminCount;
}
