using AdminDashboard.Commands.CategoryCommand;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications;

namespace AdminDashboard.Handlers.CategoryHandler
{
    public class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteCategoryCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ApiResponse> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
        {
            var category = await _unitOfWork.Repository<Category>().GetEntityAsync(request.Id, cancellationToken);
            if (category == null)
                return new ApiResponse(404, "التصنيف غير موجود.");

            var courses = new BaseSpecification<Course>(course => course.CategoryId == request.Id);
            if (await _unitOfWork.Repository<Course>().CountAsync(courses, cancellationToken) > 0)
                return new ApiResponse(400, "لا يمكن حذف التصنيف لأنه يحتوي على كورسات. احذف كورساته أولاً.");

            var assessments = new BaseSpecification<Assessment>(assessment => assessment.CategoryId == request.Id);
            if (await _unitOfWork.Repository<Assessment>().CountAsync(assessments, cancellationToken) > 0)
                return new ApiResponse(400, "لا يمكن حذف التصنيف لأن له اختباراً وشهادات مرتبطة به.");

            // Hidden rather than erased: removing the row would take everything linked to it along.
            category.IsDeleted = true;
            await _unitOfWork.Complete(cancellationToken);

            return new ApiResponse(200, "تم حذف التصنيف بنجاح.");
        }
    }
}
