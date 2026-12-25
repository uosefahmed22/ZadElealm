using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Apis.Helpers;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class RegisterCommandHandler : BaseCommandHandler<RegisterCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly StudentAccountCreator _accountCreator;
        private readonly ConfirmationEmailSender _confirmationEmail;
        private readonly IClosedAccountLookup _closedAccounts;

        public RegisterCommandHandler(
            UserManager<AppUser> userManager,
            StudentAccountCreator accountCreator,
            ConfirmationEmailSender confirmationEmail,
            IClosedAccountLookup closedAccounts)
        {
            _userManager = userManager;
            _closedAccounts = closedAccounts;
            _accountCreator = accountCreator;
            _confirmationEmail = confirmationEmail;
        }

        public override async Task<ApiResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
        {
            var existingUser = await _userManager.FindByEmailAsync(request.RegisterDto.Email);
            if (existingUser != null)
                return new ApiResponse(400, "المستخدم موجود بالفعل");
            if (await _closedAccounts.HasClosedAccountAsync(request.RegisterDto.Email, cancellationToken))
                return new ApiResponse(400, ClosedAccountLookup.Message);

            var (user, error) = await _accountCreator.CreateAsync(request.RegisterDto);
            if (error != null)
                return error;

            var emailSent = await _confirmationEmail.SendAsync(
                user!,
                AccountEmailTemplates.WelcomeConfirmation,
                cancellationToken);
            if (!emailSent)
            {
                await _accountCreator.RemoveAsync(user!);
                return new ApiResponse(500, "فشل في إرسال البريد الإلكتروني للتأكيد");
            }

            return new ApiResponse(200, "تم إنشاء الحساب بنجاح. يرجى التحقق من بريدك الإلكتروني لتأكيد الحساب");
        }
    }
}
