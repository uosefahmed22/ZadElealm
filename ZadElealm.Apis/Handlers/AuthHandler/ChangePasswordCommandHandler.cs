using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class ChangePasswordCommandHandler : BaseCommandHandler<ChangePasswordCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;

        public ChangePasswordCommandHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public override async Task<ApiResponse> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود");
            
            var result = await _userManager.ChangePasswordAsync(user,request.ChangePasswordDto.CurrentPassword,request.ChangePasswordDto.NewPassword);

            if (!result.Succeeded)
                return new ApiResponse(400, result.Errors.FirstOrDefault()?.Description ?? "تعذر تغيير كلمة المرور");

            return new ApiResponse(200, "كلمة المرور تم تغييرها بنجاح");
        }
    }
}
