using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class DeleteAccountCommand : BaseCommand<ApiResponse>
    {
        public string UserId { get; set; }
        public string Password { get; set; }
        public DeleteAccountCommand(string userId, string password)
        {
            UserId = userId;
            Password = password;
        }
    }
}
