using AdminDashboard.Dto;
using MediatR;

namespace AdminDashboard.Queries.CategoryQuery
{
    public class GetAllCategoriesQuery : IRequest<IReadOnlyList<DashboardCategoryDto>>
    {
    }
}
