using AdminDashboard.Commands.CourseCommand;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;

namespace AdminDashboard.Handlers.CourseHandler
{
    public class DeleteCourseCommandHandler : IRequestHandler<DeleteCourseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteCourseCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(DeleteCourseCommand command, CancellationToken cancellationToken)
        {
            var course = await _unitOfWork.Repository<Course>().GetEntityAsync(command.Id, cancellationToken);
            if (course == null)
                return false;

            // Hidden rather than erased: removing the row would erase every student's progress in it.
            course.IsDeleted = true;
            await _unitOfWork.Complete(cancellationToken);
            return true;
        }
    }
}
