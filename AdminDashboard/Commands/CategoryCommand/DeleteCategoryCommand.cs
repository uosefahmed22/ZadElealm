using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.CategoryCommand
{
    public class DeleteCategoryCommand : IRequest<ApiResponse>
    {
        public int Id { get; set; }

        public DeleteCategoryCommand(int id)
        {
            Id = id;
        }
    }
}
