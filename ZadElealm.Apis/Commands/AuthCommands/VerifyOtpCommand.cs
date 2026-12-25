using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class VerifyOtpCommand : BaseCommand<ApiResponse>
    {
        public string Email { get; }
        public string Otp { get; }

        public VerifyOtpCommand(string email, string otp)
        {
            Email = email;
            Otp = otp;
        }
    }
}
