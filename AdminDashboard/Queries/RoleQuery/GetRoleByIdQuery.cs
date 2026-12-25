using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.RoleQuery
{
    /// <summary>Returns null when the role does not exist.</summary>
    public class GetRoleByIdQuery : IRequest<RoleViewModel?>
    {
        public string Id { get; set; }
    }
}
