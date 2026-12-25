using ZadElealm.Apis.Dtos;
using ZadElealm.Apis.Commands.UserRankCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Policies;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Core.Specifications.UserRank;

namespace ZadElealm.Apis.Handlers.UserRankHandler
{
    public sealed class RefreshRankDashboardCommandHandler
        : BaseCommandHandler<RefreshRankDashboardCommand, ApiDataResponse>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRankCalculator _rankCalculator;

        public RefreshRankDashboardCommandHandler(
            IUnitOfWork unitOfWork,
            IUserRankCalculator rankCalculator)
        {
            _unitOfWork = unitOfWork;
            _rankCalculator = rankCalculator;
        }

        public override async Task<ApiDataResponse> Handle(
            RefreshRankDashboardCommand request,
            CancellationToken cancellationToken)
        {
            await _rankCalculator.CalculatePoints(request.UserId);

            var currentUser = await _unitOfWork.Repository<UserRank>()
                .GetEntityWithSpecNoTrackingAsync(new UserRankWithUserSpecification(request.UserId));

            if (currentUser == null)
            {
                return new ApiDataResponse(404, null, "تعذر العثور على تصنيف المستخدم");
            }

            var leaders = await _unitOfWork.Repository<UserRank>()
                .GetAllWithSpecNoTrackingAsync(new TopRankedUsersSpecification(request.Take));

            var response = new RankDashboardDto
            {
                CurrentUser = new StudentRankSummaryDto
                {
                    TotalPoints = currentUser.TotalPoints,
                    Rank = currentUser.Rank.ToString(),
                    CompletedCoursesCount = currentUser.CompletedCoursesCount,
                    CertificatesCount = currentUser.CertificatesCount,
                    AverageQuizScore = currentUser.AverageQuizScore,
                    LastUpdated = DateTime.SpecifyKind(currentUser.LastUpdated, DateTimeKind.Utc),
                    PointsBreakdown = new RankPointsBreakdownDto
                    {
                        CompletedCoursesPoints = currentUser.CompletedCoursesCount
                            * UserRankPolicy.PointsPerCompletedCourse,
                        CertificatesPoints = currentUser.CertificatesCount
                            * UserRankPolicy.PointsPerCertificate,
                        QuizAverageBonusPoints = UserRankPolicy.CalculateQuizAverageBonus(
                            currentUser.AverageQuizScore),
                        PointsPerCompletedCourse = UserRankPolicy.PointsPerCompletedCourse,
                        PointsPerCertificate = UserRankPolicy.PointsPerCertificate,
                        QuizAverageContributionPercentage =
                            UserRankPolicy.QuizAverageContributionPercentage
                    }
                },
                Leaders = leaders.Select((rank, index) => new LeaderboardEntryDto
                {
                    Position = index + 1,
                    DisplayName = string.IsNullOrWhiteSpace(rank.User?.DisplayName)
                        ? "طالب زاد العلم"
                        : rank.User.DisplayName,
                    ImageUrl = rank.User?.ImageUrl,
                    TotalPoints = rank.TotalPoints,
                    Rank = rank.Rank.ToString(),
                    CompletedCoursesCount = rank.CompletedCoursesCount,
                    IsCurrentUser = rank.UserId == request.UserId
                }).ToList(),
                Tiers = UserRankPolicy.Tiers.Select(tier => new RankTierDto
                {
                    Rank = tier.Rank.ToString(),
                    MinimumPoints = tier.MinimumPoints,
                    MaximumPoints = tier.MaximumPoints
                }).ToList()
            };

            return new ApiDataResponse(200, response);
        }
    }
}
