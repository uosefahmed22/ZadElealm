using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.RoleCommand
{
    public class DeleteRoleCommand : IRequest<ApiResponse>
    {
        public string Id { get; set; }
    }
}