using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Repositories;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class ResetPasswordCommandHandler : BaseCommandHandler<ResetPasswordCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly PasswordResetPermission _resetPermission;
        private readonly IRefreshTokenRepository _refreshTokens;

        public ResetPasswordCommandHandler(
            UserManager<AppUser> userManager,
            PasswordResetPermission resetPermission,
            IRefreshTokenRepository refreshTokens)
        {
            _userManager = userManager;
            _resetPermission = resetPermission;
            _refreshTokens = refreshTokens;
        }

        public override async Task<ApiResponse> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.ResetPasswordDto.Email);
            if (user == null)
            {
                return new ApiResponse(404, "المستخدم غير موجود");
            }

            if (!_resetPermission.IsGranted(request.ResetPasswordDto.Email, request.ResetPasswordDto.ResetToken))
            {
                return new ApiResponse(400, "رمز التحقق غير صالح أو منتهي الصلاحية");
            }

            var isOldPasswordEqualNew = await _userManager.CheckPasswordAsync(user, request.ResetPasswordDto.NewPassword);
            if (isOldPasswordEqualNew)
            {
                return new ApiResponse(400, "كلمة المرور الجديدة يجب أن تكون مختلفة عن كلمة المرور القديمة");
            }

            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, request.ResetPasswordDto.NewPassword);

            if (resetResult.Succeeded)
            {
                _resetPermission.Revoke(request.ResetPasswordDto.Email);
                // Whoever was signed in with the old password must sign in again.
                await _refreshTokens.RevokeAllAsync(user.Id);
                // Wrong guesses of the forgotten password must not keep the student out now.
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                return new ApiResponse(200, "تم إعادة تعيين كلمة المرور بنجاح");
            }

            var errors = string.Join(", ", resetResult.Errors.Select(e => e.Description));
            return new ApiResponse(400, $"فشل في إعادة تعيين كلمة المرور: {errors}");
        }
    }
}
