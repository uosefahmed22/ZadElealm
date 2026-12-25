using ZadElealm.Core.Errors;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Core.Service
{
    public interface IQuizService
    {
        Task<ApiResponse> CreateQuizAsync(CreateQuizDto quizDto);
        /// <summary>
        /// Creates the course's quiz, or replaces the questions of the one it has. The quiz itself stays, and with
        /// it the results and certificates students already earned.
        /// </summary>
        Task<ApiResponse> PublishCourseQuizAsync(CreateQuizDto quizDto);
        Task<ApiDataResponse> SubmitQuizAsync(string userId, QuizSubmissionDto submission);
    }
}
