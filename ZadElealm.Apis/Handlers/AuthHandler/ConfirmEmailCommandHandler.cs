using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Helpers;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Options;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class ConfirmEmailCommandHandler : BaseCommandHandler<ConfirmEmailCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly AppUrlOptions _urls;

        public ConfirmEmailCommandHandler(UserManager<AppUser> userManager, IOptions<AppUrlOptions> urls)
        {
            _userManager = userManager;
            _urls = urls.Value;
        }
        public override async Task<ApiResponse> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
        {

            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود");

            if (user.EmailConfirmed)
                return new ApiResponse(400, "البريد الإلكتروني مؤكد بالفعل");

            if (ConfirmationLinkFactory.TryDecodeToken(request.Token, out var token) &&
                (await _userManager.ConfirmEmailAsync(user, token)).Succeeded)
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
