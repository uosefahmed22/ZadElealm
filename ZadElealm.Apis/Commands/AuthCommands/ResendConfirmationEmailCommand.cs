using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class ResendConfirmationEmailCommand : BaseCommand<ApiResponse>
    {
        public string Email { get; }

        public ResendConfirmationEmailCommand(string email)
        {
            Email = email;
        }
    }
}
