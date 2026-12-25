using Microsoft.AspNetCore.Identity;
using System.Text;
using Microsoft.Extensions.Options;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Helpers;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Auth;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Options;

namespace ZadElealm.Apis.Handlers.Auth
{
    public class ConfirmEmailQueryHandler : BaseQueryHandler<ConfirmEmailQuery, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly AppUrlOptions _urls;

        public ConfirmEmailQueryHandler(UserManager<AppUser> userManager, IOptions<AppUrlOptions> urls)
        {
            _userManager = userManager;
            _urls = urls.Value;
        }
        public override async Task<ApiResponse> Handle(ConfirmEmailQuery request, CancellationToken cancellationToken)
        {

            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود");

            if (user.EmailConfirmed)
                return new ApiResponse(400, "البريد الإلكتروني مؤكد بالفعل");

            var decodedToken = ConfirmationLinkFactory.DecodeToken(request.Token);

            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
            if (result.Succeeded)
            {
                return new ApiDataResponse(
                    200,
                    "تم تأكيد البريد الإلكتروني بنجاح",
                    AuthUrlBuilder.BuildFrontendLoginUrl(_urls.FrontendBaseUrl));
            }

            return new ApiResponse(400, "فشل في تأكيد البريد الإلكتروني. الرمز غير صالح أو منتهي الصلاحية");
        }
    }
}
