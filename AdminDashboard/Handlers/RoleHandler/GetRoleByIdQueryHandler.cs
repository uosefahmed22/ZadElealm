using AdminDashboard.Models;
using AdminDashboard.Queries.RoleQuery;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace AdminDashboard.Handlers.RoleHandler
{
    public class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, RoleViewModel?>
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public GetRoleByIdQueryHandler(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        public async Task<RoleViewModel?> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
        {
            var role = await _roleManager.FindByIdAsync(request.Id);
            return role == null ? null : new RoleViewModel { Id = role.Id, Name = role.Name };
        }
    }
}
