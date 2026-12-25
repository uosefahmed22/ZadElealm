using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Quaries.QuizQuery
{
    public class GetQuizQuery : BaseQuery<ApiResponse>
    {
        public int QuizId { get; }
        public string UserId { get; }

        public GetQuizQuery(int quizId, string userId)
        {
            QuizId = quizId;
            UserId = userId;
        }
    }
}
