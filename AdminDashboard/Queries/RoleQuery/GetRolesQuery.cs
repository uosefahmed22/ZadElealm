using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AdminDashboard.Queries.RoleQuery
{
    public class GetRolesQuery : IRequest<List<IdentityRole>>
    {
    }
}
