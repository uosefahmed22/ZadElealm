using ZadElealm.Apis.Quaries.AchievementQueries;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AchievementHandler;

public sealed class GetMyAchievementsQueryHandler : BaseQueryHandler<GetMyAchievementsQuery, ApiResponse>
{
    private readonly IAchievementService _achievementService;

    public GetMyAchievementsQueryHandler(IAchievementService achievementService)
    {
        _achievementService = achievementService;
    }

    public override async Task<ApiResponse> Handle(
        GetMyAchievementsQuery request,
        CancellationToken cancellationToken)
        => new ApiDataResponse(
            200,
            await _achievementService.GetMineAsync(request.UserId, cancellationToken));
}
