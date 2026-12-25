using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class SendChangeEmailOtpCommand : BaseCommand<ApiResponse>
    {
        public string OldEmail { get; set; }
        public string password { get; set; }
        public string NewEmail { get; set; }
        public SendChangeEmailOtpCommand(string oldEmail, string password, string newEmail)
        {
            OldEmail = oldEmail;
            this.password = password;
            NewEmail = newEmail;
        }
    }
}
