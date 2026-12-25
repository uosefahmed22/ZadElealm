using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Core.Service
{
    public interface ISendEmailService
    {
        Task<ApiDataResponse> SendEmailAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default);
    }
}
