using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.Service.IdentityService
{
    public class CheckPasswordService : ICheckPasswordService
    {
        private readonly UserManager<AppUser> _userManager;

        public CheckPasswordService(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<ApiResponse> CheckPasswordAsync(string email, string password)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return new ApiResponse(404, "المستخدم غير موجود");
            }

            var result = await _userManager.CheckPasswordAsync(user, password);
            if (!result)
            {
                return new ApiResponse(400, "كلمة المرور غير صحيحة");
            }

            return new ApiResponse(200, "تم التحقق من كلمة المرور بنجاح");
        }
    }
}
