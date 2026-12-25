using AdminDashboard.Commands.CategoryCommand;
using AdminDashboard.Mappers;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;

namespace AdminDashboard.Handlers.CategoryHandler
{
    public class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IImageService _imageService;

        public CreateCategoryCommandHandler(IUnitOfWork unitOfWork, IImageService imageService)
        {
            _unitOfWork = unitOfWork;
            _imageService = imageService;
        }

        public async Task<ApiResponse> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
        {
            if (request.ImageUrl == null)
                return new ApiResponse(400, "صورة التصنيف مطلوبة.");

            var uploadedImage = await _imageService.UploadImageAsync(request.ImageUrl);
            if (uploadedImage.Data is not string imageUrl)
                return new ApiResponse(400, uploadedImage.Message);

            await _unitOfWork.Repository<Category>().AddAsync(request.ToEntity(imageUrl), cancellationToken);
            await _unitOfWork.Complete(cancellationToken);

            return new ApiResponse(200, "تمت إضافة التصنيف بنجاح.");
        }
    }
}
