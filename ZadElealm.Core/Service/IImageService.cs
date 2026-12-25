using Microsoft.AspNetCore.Http;
using ZadElealm.Core.Errors;

namespace ZadElealm.Core.Service
{
    public interface IImageService
    {
        Task<ApiDataResponse> UploadImageAsync(IFormFile imageFile);
        Task<ApiDataResponse> DeleteImageAsync(string imageUrl);
    }
}
