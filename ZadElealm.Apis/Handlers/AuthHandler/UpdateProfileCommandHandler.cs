using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class UpdateProfileCommandHandler : BaseCommandHandler<UpdateProfileCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;

        public UpdateProfileCommandHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }
        public override async Task<ApiResponse> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود");

            if (request.DisplayName == null && request.PhoneNumber == null)
                return new ApiResponse(400, "يجب إرسال بيان واحد على الأقل للتحديث");

            if (request.DisplayName != null)
                user.DisplayName = request.DisplayName.Trim();
            if (request.PhoneNumber != null)
                user.PhoneNumber = request.PhoneNumber.Trim();
            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                return new ApiResponse(400, "فشل تحديث البيانات");
            }

            return new ApiResponse(200, "تم تحديث البيانات بنجاح");
        }
    }
}
