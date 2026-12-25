using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Auth;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Handlers.AuthHandler
{
    public class GetCurrentUserQueryHandler : BaseQueryHandler<GetCurrentUserQuery, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;

        public GetCurrentUserQueryHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public override async Task<ApiResponse> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);

            if (user == null)
                return new ApiResponse(401, "المستخدم غير موجود");

            // Asking who is signed in must not open another session, so there is no refresh token here.
            return new ApiDataResponse(200, new UserDTO
            {
                DisplayName = user.DisplayName,
                Email = user.Email!,
                Token = request.AccessToken!
            });
        }
    }
}
