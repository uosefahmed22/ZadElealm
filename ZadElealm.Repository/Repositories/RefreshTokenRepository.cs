using Microsoft.EntityFrameworkCore;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Repositories;
using ZadElealm.Repository.Data.Datbases;

namespace ZadElealm.Repository.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _dbContext;

    public RefreshTokenRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(RefreshToken refreshToken)
    {
        await _dbContext.RefreshTokens.AddAsync(refreshToken);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<RefreshToken?> FindAsync(string token)
        => await _dbContext.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Token == token);

    public async Task RevokeAsync(RefreshToken refreshToken)
    {
        refreshToken.IsRevoked = true;
        _dbContext.RefreshTokens.Update(refreshToken);
        await _dbContext.SaveChangesAsync();
    }

    public async Task RevokeAllAsync(string userId, string? exceptJwtId = null)
        => await _dbContext.RefreshTokens
            .Where(token => token.UserId == userId && !token.IsRevoked && token.JwtId != exceptJwtId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.IsRevoked, true));

    public async Task<TReplacement?> RedeemAsync<TReplacement>(
        int refreshTokenId,
        DateTime nowUtc,
        Func<Task<TReplacement>> issueReplacement)
        where TReplacement : class
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // The conditions are part of the update itself, so only one of two concurrent requests wins.
        var redeemedTokens = await _dbContext.RefreshTokens
            .Where(x => x.Id == refreshTokenId &&
                        !x.Used &&
                        !x.IsRevoked &&
                        !x.Invalidated &&
                        x.ExpiryDate >= nowUtc)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Used, true)
                .SetProperty(x => x.IsRevoked, true));

        if (redeemedTokens != 1)
        {
            await transaction.RollbackAsync();
            return null;
        }

        var replacement = await issueReplacement();
        await transaction.CommitAsync();
        return replacement;
    }
}
