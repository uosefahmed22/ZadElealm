using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.Auth
{
    public class GetCurrentUserQuery : BaseQuery<ApiResponse>
    {
        public string UserId { get; }
        public string? AccessToken { get; }

        public GetCurrentUserQuery(string userId, string? accessToken)
        {
            UserId = userId;
            AccessToken = accessToken;
        }
    }
}
