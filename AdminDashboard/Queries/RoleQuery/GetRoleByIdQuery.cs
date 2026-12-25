using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AdminDashboard.Queries.RoleQuery
{
    public class GetRoleByIdQuery : IRequest<IdentityRole>
    {
        public string Id { get; set; }
    }
}
