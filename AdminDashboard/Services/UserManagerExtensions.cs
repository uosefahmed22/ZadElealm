using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Services;

public static class UserManagerExtensions
{
    /// <summary>
    /// Finds deactivated accounts too. The database hides them by default, so an admin could switch an
    /// account off but never open it again to switch it back on.
    /// </summary>
    public static async Task<AppUser?> FindByIdIncludingInactiveAsync(
        this UserManager<AppUser> userManager,
        string? id,
        CancellationToken cancellationToken)
        => id == null
            ? null
            : await userManager.FindByIdAsync(id)
              ?? await userManager.Users.IgnoreQueryFilters().FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
}
