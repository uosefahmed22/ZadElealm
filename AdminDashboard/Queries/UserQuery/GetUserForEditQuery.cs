using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.UserQuery
{
    public class GetUserForEditQuery : IRequest<UserRolesViewModel?>
    {
        public string UserId { get; set; }
    }
}
