using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Accounts;

public interface IClosedAccountLookup
{
    /// <summary>
    /// Whether the email belongs to an account that was closed. Such accounts are hidden from every
    /// normal search, yet they still hold their email.
    /// </summary>
    Task<bool> HasClosedAccountAsync(string email, CancellationToken cancellationToken);
}

public sealed class ClosedAccountLookup : IClosedAccountLookup
{
    /// <summary>What the visitor is told when the email they typed belongs to a closed account.</summary>
    public const string Message = "هذا البريد مرتبط بحساب مغلق. استخدم بريدًا آخر أو تواصل مع إدارة المنصة";

    private readonly UserManager<AppUser> _userManager;

    public ClosedAccountLookup(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public Task<bool> HasClosedAccountAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = _userManager.NormalizeEmail(email);
        return _userManager.Users
            .IgnoreQueryFilters()
            .AnyAsync(user => user.IsDeleted && user.NormalizedEmail == normalizedEmail, cancellationToken);
    }
}
