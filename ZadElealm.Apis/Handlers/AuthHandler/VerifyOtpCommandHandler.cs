using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class VerifyOtpCommandHandler : BaseCommandHandler<VerifyOtpCommand, ApiResponse>
    {
        private readonly IOtpService _otpService;
        private readonly PasswordResetPermission _resetPermission;

        public VerifyOtpCommandHandler(
            IOtpService otpService,
            PasswordResetPermission resetPermission)
        {
            _otpService = otpService;
            _resetPermission = resetPermission;
        }

        public override async Task<ApiResponse> Handle(VerifyOtpCommand request, CancellationToken cancellationToken)
        {
            var isValidOtp = await Task.Run(() =>
                _otpService.IsValidOtp(request.Email, request.Otp));

            if (!isValidOtp)
            {
                return new ApiResponse(400, "الرمز المؤقت غير صحيح.");
            }

            _resetPermission.Grant(request.Email);

            return new ApiResponse(200, "تم التحقق من الرمز بنجاح");
        }
    }
}
