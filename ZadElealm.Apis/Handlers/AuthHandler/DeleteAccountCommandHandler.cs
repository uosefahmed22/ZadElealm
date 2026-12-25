using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Repositories;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class DeleteAccountCommandHandler : BaseCommandHandler<DeleteAccountCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IRefreshTokenRepository _refreshTokens;

        public DeleteAccountCommandHandler(
            UserManager<AppUser> userManager,
            IRefreshTokenRepository refreshTokens)
        {
            _userManager = userManager;
            _refreshTokens = refreshTokens;
        }
        public override async Task<ApiResponse> Handle(DeleteAccountCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
            {
                return new ApiResponse(404, "المستخدم غير موجود");
            }

            if (string.IsNullOrEmpty(request.Password) || !await _userManager.CheckPasswordAsync(user, request.Password))
            {
                return new ApiResponse(400, "كلمة المرور غير صحيحة");
            }

            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return new ApiResponse(400, "فشل حذف الحساب");
            }
            await _refreshTokens.RevokeAllAsync(user.Id);

            return new ApiResponse(200, "تم حذف الحساب بنجاح");
        }
    }
}
