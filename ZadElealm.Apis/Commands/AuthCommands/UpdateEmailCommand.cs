using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class UpdateEmailCommand : BaseCommand<ApiResponse>
    {
        public string UserId { get; set; }
        public string NewEmail { get; set; }
        public string Token { get; set; }
        public UpdateEmailCommand(string userId, string newEmail, string token)
        {
            UserId = userId;
            NewEmail = newEmail;
            Token = token;
        }
    }
}
