using ZadElealm.Core.Errors;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Core.Service
{
    public interface IQuizService
    {
        Task<ApiResponse> CreateQuizAsync(CreateQuizDto quizDto);
        Task<ApiDataResponse> SubmitQuizAsync(string userId, QuizSubmissionDto submission);
    }
}
