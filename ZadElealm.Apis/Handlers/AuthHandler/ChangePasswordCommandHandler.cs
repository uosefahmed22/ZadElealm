using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Repositories;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class ChangePasswordCommandHandler : BaseCommandHandler<ChangePasswordCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IRefreshTokenRepository _refreshTokens;

        public ChangePasswordCommandHandler(
            UserManager<AppUser> userManager,
            IRefreshTokenRepository refreshTokens)
        {
            _userManager = userManager;
            _refreshTokens = refreshTokens;
        }

        public override async Task<ApiResponse> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود");
            
            var result = await _userManager.ChangePasswordAsync(user,request.ChangePasswordDto.CurrentPassword,request.ChangePasswordDto.NewPassword);

            if (!result.Succeeded)
                return new ApiResponse(400, result.Errors.FirstOrDefault()?.Description ?? "تعذر تغيير كلمة المرور");

            await _refreshTokens.RevokeAllAsync(user.Id, exceptJwtId: request.CurrentJwtId);

            return new ApiResponse(200, "كلمة المرور تم تغييرها بنجاح");
        }
    }
}
