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
        private readonly ISendEmailService _sendEmailService;
        private readonly EmailRateLimiter _rateLimiter;
        private readonly ConfirmationLinkFactory _confirmationLinks;

        public ResendConfirmationEmailCommandHandler(
            UserManager<AppUser> userManager,
            ISendEmailService sendEmailService,
            ConfirmationLinkFactory confirmationLinks)
        {
            _userManager = userManager;
            _sendEmailService = sendEmailService;
            _rateLimiter = new EmailRateLimiter();
            _confirmationLinks = confirmationLinks;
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

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var callbackUrl = _confirmationLinks.Create(token, user.Id);

            var emailResult = await _sendEmailService.SendEmailAsync(new EmailMessage
            {
                To = user.Email,
                Subject = "تأكيد البريد الإلكتروني",
                Body = AccountEmailTemplates.ConfirmationReminder(user.DisplayName, callbackUrl)
            }, cancellationToken);

            if (emailResult.StatusCode != 200)
            {
                return new ApiResponse(503, "تعذر إرسال رسالة التأكيد حاليًا، حاول مرة أخرى لاحقًا");
            }

            _rateLimiter.RecordAttempt(request.Email);

            return new ApiResponse(200, "تم إرسال رسالة التأكيد بنجاح");
        }
    }
}
