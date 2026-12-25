using AdminDashboard.Dto;
using MediatR;

namespace AdminDashboard.Queries.CategoryQuery
{
    public class GetCategoryByIdQuery : IRequest<CreateCategoryDto?>
    {
        public int Id { get; set; }
    }
}
