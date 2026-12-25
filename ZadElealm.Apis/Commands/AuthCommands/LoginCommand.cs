using ZadElealm.Apis.Dtos.Auth;
using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class LoginCommand : BaseCommand<ApiResponse>
    {
        public LoginDTO LoginDto { get; }

        public LoginCommand(LoginDTO loginDto)
        {
            LoginDto = loginDto;
        }
    }
}
