using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class UpdateProfileImageCommand : BaseCommand<ApiResponse>
    {
        public string UserId { get; }
        public IFormFile? File { get; }

        public UpdateProfileImageCommand(string userId, IFormFile? file)
        {
            UserId = userId;
            File = file;
        }
    }
}
