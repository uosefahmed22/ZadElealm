using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.RoleCommand
{
    public class CreateRoleCommand : IRequest<ApiResponse>
    {
        public string Name { get; set; }
    }
}
