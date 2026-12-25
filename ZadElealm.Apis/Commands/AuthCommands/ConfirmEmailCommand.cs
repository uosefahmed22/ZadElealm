using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class ConfirmEmailCommand : BaseCommand<ApiResponse>
    {
        public string UserId { get; }
        public string Token { get; }  

        public ConfirmEmailCommand(string userId, string token)
        {
            UserId = userId;
            Token = token;
        }
    }
}
