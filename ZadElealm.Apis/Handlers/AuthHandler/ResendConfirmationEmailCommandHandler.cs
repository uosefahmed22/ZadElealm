using Microsoft.AspNetCore.Identity;
using System.Net;
using System.Text;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Commands.Auth;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Helpers;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.Auth
{
    public class ResendConfirmationEmailCommandHandler : BaseCommandHandler<ResendConfirmationEmailCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly ConfirmationEmailSender _confirmationEmail;
        private readonly EmailRateLimiter _rateLimiter;

        public ResendConfirmationEmailCommandHandler(
            UserManager<AppUser> userManager,
            ConfirmationEmailSender confirmationEmail)
        {
            _userManager = userManager;
            _confirmationEmail = confirmationEmail;
            _rateLimiter = new EmailRateLimiter();
        }

        public override async Task<ApiResponse> Handle(ResendConfirmationEmailCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود");

            if (user.EmailConfirmed)
                return new ApiResponse(400, "البريد الإلكتروني مؤكد بالفعل");

            // Check rate limiting
            var (canSend, waitTime) = _rateLimiter.CanSendEmail(request.Email);
            if (!canSend)
            {
                var minutes = Math.Ceiling(waitTime.Value.TotalMinutes);
                var hours = Math.Ceiling(waitTime.Value.TotalHours);
                var days = Math.Ceiling(waitTime.Value.TotalDays);

                string waitMessage = waitTime.Value.TotalMinutes switch
                {
                    <= 60 => $"يرجى الانتظار {ZadElealm.Core.Localization.ArabicNumerals.Format(minutes, 0)} دقيقة قبل إعادة المحاولة",
                    <= 1440 => $"يرجى الانتظار {ZadElealm.Core.Localization.ArabicNumerals.Format(hours, 0)} ساعة قبل إعادة المحاولة",
                    _ => $"يرجى الانتظار {ZadElealm.Core.Localization.ArabicNumerals.Format(days, 0)} يوم قبل إعادة المحاولة"
                };

                return new ApiResponse(429, waitMessage);
            }

            var emailSent = await _confirmationEmail.SendAsync(
                user,
                AccountEmailTemplates.ConfirmationReminder,
                cancellationToken);
            if (!emailSent)
            {
                return new ApiResponse(503, "تعذر إرسال رسالة التأكيد حاليًا، حاول مرة أخرى لاحقًا");
            }

            _rateLimiter.RecordAttempt(request.Email);

            return new ApiResponse(200, "تم إرسال رسالة التأكيد بنجاح");
        }
    }
}
