using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Apis.Helpers;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class UpdateEmailCommandHandler : BaseCommandHandler<UpdateEmailCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IOtpService _otpService;
        private readonly ISendEmailService _sendEmailService;
        private readonly IClosedAccountLookup _closedAccounts;

        public UpdateEmailCommandHandler(UserManager<AppUser> userManager,
            IOtpService otpService,
            ISendEmailService sendEmailService,
            IClosedAccountLookup closedAccounts)
        {
            _closedAccounts = closedAccounts;
            _userManager = userManager;
            _otpService = otpService;
            _sendEmailService = sendEmailService;
        }

        public override async Task<ApiResponse> Handle(UpdateEmailCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
            {
                return new ApiResponse(404, "المستخدم غير موجود");
            }

            var isValidOtp = _otpService.IsValidOtp(request.NewEmail, request.Token);
            if (!isValidOtp)
            {
                return new ApiResponse(400, "الرمز غير صحيح او منتهي الصلاحية");
            }

            // Somebody may have registered with it while the code was on its way.
            var emailOwner = await _userManager.FindByEmailAsync(request.NewEmail);
            if (emailOwner != null && emailOwner.Id != user.Id)
            {
                return new ApiResponse(400, "البريد الإلكتروني موجود بالفعل");
            }

            if (await _closedAccounts.HasClosedAccountAsync(request.NewEmail, cancellationToken))
            {
                return new ApiResponse(400, ClosedAccountLookup.Message);
            }

            // The user name follows the email, so the old address is free for its next owner.
            user.UserName = request.NewEmail;
            var result = await _userManager.SetEmailAsync(user, request.NewEmail);
            if (!result.Succeeded)
            {
                return new ApiResponse(400, "فشل تحديث البريد الإلكتروني");
            }

            user.EmailConfirmed = true;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                return new ApiResponse(400, "فشل تأكيد البريد الإلكتروني الجديد");
            }
            var newAddressMessage = new EmailMessage
            {
                To = request.NewEmail,
                Subject = "تم تحديث البريد الإلكتروني",
                Body = AccountEmailTemplates.EmailChangedNewAddress()
            };
            await _sendEmailService.SendEmailAsync(newAddressMessage, cancellationToken);

            return new ApiResponse(200, "لقد تم تحديث البريد الإلكتروني بنجاح");
        }
    }
}
