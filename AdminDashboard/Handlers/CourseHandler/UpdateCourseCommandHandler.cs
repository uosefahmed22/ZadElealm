using AdminDashboard.Commands.CourseCommand;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;

namespace AdminDashboard.Handlers.CourseHandler
{
    public class UpdateCourseCommandHandler : IRequestHandler<UpdateCourseCommand, ApiResponse>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IImageService _imageService;

        public UpdateCourseCommandHandler(IUnitOfWork unitOfWork, IImageService imageService)
        {
            _unitOfWork = unitOfWork;
            _imageService = imageService;
        }

        public async Task<ApiResponse> Handle(UpdateCourseCommand command, CancellationToken cancellationToken)
        {
            var form = command.CourseDto;
            var course = await _unitOfWork.Repository<Course>().GetEntityAsync(form.Id, cancellationToken);
            if (course == null)
                return new ApiResponse(404, "الكورس غير موجود.");

            // Uploaded before anything changes, so a refused image leaves the course exactly as it was.
            if (form.formFile != null)
            {
                var uploadedImage = await _imageService.UploadImageAsync(form.formFile);
                if (uploadedImage.Data is not string imageUrl)
                    return new ApiResponse(400, uploadedImage.Message);

                course.ImageUrl = imageUrl;
            }

            course.Name = form.Name;
            course.Description = form.Description;
            course.Author = form.Author;
            course.CourseLanguage = form.CourseLanguage;
            await _unitOfWork.Complete(cancellationToken);

            return new ApiResponse(200, "تم تعديل الكورس بنجاح.");
        }
    }
}
