using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.RoleQuery
{
    public class GetRolesQuery : IRequest<IReadOnlyList<RoleViewModel>>
    {
    }
}
