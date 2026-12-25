using AdminDashboard.Middlewares;
using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.RoleCommand
{
    public class UpdateRoleCommand : IRequest<ApiResponse>
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }
}
