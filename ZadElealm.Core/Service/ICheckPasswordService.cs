using ZadElealm.Core.Errors;

namespace ZadElealm.Core.Service
{
    public interface ICheckPasswordService
    {
        Task<ApiResponse> CheckPasswordAsync(string email, string password);
    }
}
