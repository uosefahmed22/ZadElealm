using AdminDashboard.Models;
using AdminDashboard.Queries.RoleQuery;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AdminDashboard.Handlers.RoleHandler
{
    public class GetRolesQueryHandler : IRequestHandler<GetRolesQuery, IReadOnlyList<RoleViewModel>>
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public GetRolesQueryHandler(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        public async Task<IReadOnlyList<RoleViewModel>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
        {
            return await _roleManager.Roles
                .Select(role => new RoleViewModel { Id = role.Id, Name = role.Name })
                .ToListAsync(cancellationToken);
        }
    }
}
