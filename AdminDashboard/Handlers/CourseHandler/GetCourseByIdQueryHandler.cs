using AdminDashboard.Dto;
using AdminDashboard.Queries.CourseQuery;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;

namespace AdminDashboard.Handlers.CourseHandler
{
    public class GetCourseByIdQueryHandler : IRequestHandler<GetCourseByIdQuery, DashboardCourseDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCourseByIdQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<DashboardCourseDto> Handle(GetCourseByIdQuery query, CancellationToken cancellationToken)
        {
            var course = await _unitOfWork.Repository<Course>().GetEntityWithNoTrackingAsync(query.Id);
            if (course == null)
                return null;

            return new DashboardCourseDto
            {
                Id = course.Id,
                Name = course.Name,
                Image = course.ImageUrl,
                Description = course.Description,
                Author = course.Author,
                CourseLanguage = course.CourseLanguage,
            };
        }
    }
}