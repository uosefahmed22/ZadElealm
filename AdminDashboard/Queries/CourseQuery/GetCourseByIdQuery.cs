using AdminDashboard.Dto;
using MediatR;

namespace AdminDashboard.Queries.CourseQuery
{
    public class GetCourseByIdQuery : IRequest<DashboardCourseDto>
    {
        public int Id { get; set; }
    }
}
