using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.UserQuery
{
    public class GetAllUsersQuery : IRequest<IEnumerable<UserViewModel>>
    {
    }
}
