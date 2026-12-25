using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.Certificate
{
    public class GetUserCertificatesQuery : BaseQuery<ApiResponse>
    {
        public string UserId { get; }

        public GetUserCertificatesQuery(string userId)
        {
            UserId = userId;
        }
    }

    
}
