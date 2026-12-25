using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Helpers;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class ForgetPasswordCommandHandler : BaseCommandHandler<ForgetPasswordCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IOtpService _otpService;
        private readonly ISendEmailService _sendEmailService;
        private readonly EmailRateLimiter _rateLimiter;

        public ForgetPasswordCommandHandler(
            UserManager<AppUser> userManager,
            IOtpService otpService,
            ISendEmailService sendEmailService)
        {
            _userManager = userManager;
            _otpService = otpService;
            _sendEmailService = sendEmailService;
            _rateLimiter = new EmailRateLimiter();
        }

        public override async Task<ApiResponse> Handle(ForgetPasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                return new ApiResponse(404, "المستخدم غير موجود");
            }

            var (canSend, waitTime) = _rateLimiter.CanSendEmail(request.Email);
            if (!canSend)
            {
                return new ApiResponse(429, EmailRateLimiter.DescribeWait(waitTime!.Value));
            }

            var otp = _otpService.GenerateOtp(request.Email);
            var emailMessage = new EmailMessage
            {
                To = request.Email,
                Subject = "إعادة تعيين كلمة المرور",
                Body = AccountEmailTemplates.PasswordResetOtp(user.DisplayName, otp)
            };

            var emailSent = await _sendEmailService.SendEmailAsync(emailMessage, cancellationToken);
            if (emailSent.StatusCode != 200)
            {
                return new ApiResponse(500, "فشل في إرسال البريد الإلكتروني");
            }

            _rateLimiter.RecordAttempt(request.Email);

            return new ApiResponse(200, "تم إرسال رمز التحقق بنجاح");
        }
    }
}
