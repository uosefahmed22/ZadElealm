using ZadElealm.Apis.Dtos.Auth;
using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class ChangePasswordCommand : BaseCommand<ApiResponse>
    {
        public string UserId { get; }
        /// <summary>The access token of this request; its session stays open while the others end.</summary>
        public string? CurrentJwtId { get; }
        public ChangePasswordDTO ChangePasswordDto { get; }

        public ChangePasswordCommand(string userId, string? currentJwtId, ChangePasswordDTO changePasswordDto)
        {
            UserId = userId;
            CurrentJwtId = currentJwtId;
            ChangePasswordDto = changePasswordDto;
        }
    }
}
