using AdminDashboard.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Commands.RoleCommand
{
    public class CreateRoleCommand : IRequest<ApiResponse>
    {
        public string Name { get; set; }
    }
}
