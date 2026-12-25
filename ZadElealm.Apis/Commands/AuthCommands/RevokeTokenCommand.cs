using ZadElealm.Apis.Dtos.Auth;
using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class RevokeTokenCommand : BaseCommand<ApiResponse>
    {
        public TokenRequestDto TokenRequest { get; }

        public RevokeTokenCommand(TokenRequestDto tokenRequest)
        {
            TokenRequest = tokenRequest;
        }
    }
}
