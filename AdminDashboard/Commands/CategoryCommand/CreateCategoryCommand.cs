using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.CategoryCommand
{
    public class CreateCategoryCommand : IRequest<ApiResponse>
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public IFormFile? ImageUrl { get; set; }
    }
}
