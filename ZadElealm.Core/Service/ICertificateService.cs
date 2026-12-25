using ZadElealm.Core.Errors;

namespace ZadElealm.Core.Service
{
    public interface ICertificateService
    {
        Task<ApiDataResponse> GenerateAndSaveCertificate(string userId, int quizId);
        Task<ApiDataResponse> GenerateAndSaveAssessmentCertificate(string userId, int assessmentId);
    }
}
