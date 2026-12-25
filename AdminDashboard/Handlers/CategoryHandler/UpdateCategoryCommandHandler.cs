using AdminDashboard.Commands.CategoryCommand;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;

namespace AdminDashboard.Handlers.CategoryHandler
{
    public class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IImageService _imageService;

        public UpdateCategoryCommandHandler(IUnitOfWork unitOfWork, IImageService imageService)
        {
            _unitOfWork = unitOfWork;
            _imageService = imageService;
        }

        public async Task<ApiResponse> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
        {
            var category = await _unitOfWork.Repository<Category>().GetEntityAsync(request.Id, cancellationToken);
            if (category == null)
                return new ApiResponse(404, "التصنيف غير موجود.");

            // Uploaded before anything changes, so a refused image leaves the category exactly as it was.
            if (request.ImageUrl != null)
            {
                var uploadedImage = await _imageService.UploadImageAsync(request.ImageUrl);
                if (uploadedImage.Data is not string imageUrl)
                    return new ApiResponse(400, uploadedImage.Message);

                category.ImageUrl = imageUrl;
            }

            category.Name = request.Name;
            category.Description = request.Description;
            await _unitOfWork.Complete(cancellationToken);

            return new ApiResponse(200, "تم تعديل التصنيف بنجاح.");
        }
    }
}
