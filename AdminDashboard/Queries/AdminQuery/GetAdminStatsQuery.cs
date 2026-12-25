using AdminDashboard.Dto;
using MediatR;

namespace AdminDashboard.Queries.AdminQuery
{
    public record GetAdminStatsQuery : IRequest<AdminStatsResult>;

}
