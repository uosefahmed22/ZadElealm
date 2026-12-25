using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Core.Repositories;

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken refreshToken);

    Task<RefreshToken?> FindAsync(string token);

    Task RevokeAsync(RefreshToken refreshToken);

    /// <summary>
    /// Spends a refresh token and issues its replacement in one transaction. Returns null when the
    /// token was already spent, even by a request running at the same moment; if issuing the
    /// replacement fails, the token stays usable.
    /// </summary>
    Task<TReplacement?> RedeemAsync<TReplacement>(
        int refreshTokenId,
        DateTime nowUtc,
        Func<Task<TReplacement>> issueReplacement)
        where TReplacement : class;
}
