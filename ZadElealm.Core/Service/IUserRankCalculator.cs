using ZadElealm.Apis.Dtos;
using ZadElealm.Core.Enums;

namespace ZadElealm.Core.Service
{
    public interface IUserRankCalculator
    {
        Task<int> CalculatePoints(string userId);
        UserRankEnum DetermineRank(int points);
        Task<UserRankDto?> GetUserRank(string userId);
    }
}
