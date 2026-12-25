using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AuthCommands
{
    public class UpdateProfileCommand : BaseCommand<ApiResponse>
    {
        public string? DisplayName { get; set; }
        public string? PhoneNumber { get; set; }
        public string UserId { get; set; }

        public UpdateProfileCommand( string? displayName, string? phoneNumber, string userId)
        {
            UserId = userId;
            DisplayName = displayName;
            PhoneNumber = phoneNumber;
        }
    }
}
