using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.CategoryCommand
{
    public class UpdateCategoryCommand : IRequest<ApiResponse>
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public IFormFile? ImageUrl { get; set; }
    }
}
