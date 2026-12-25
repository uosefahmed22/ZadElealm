using Microsoft.EntityFrameworkCore;

namespace ZadElealm.Core.Specifications.Quiz
{
    public class QuizWithQuestionsAndChoicesAndProgressSpecification : BaseSpecification<Core.Models.Quiz>
    {
        public QuizWithQuestionsAndChoicesAndProgressSpecification(int quizId) : base(x => x.Id == quizId)
        {
            Includes.Add(Includes => Includes.Course);

            AddThenInclude(query => query
                .Include(q => q.Questions)
                .ThenInclude(question => question.Choices));

            ApplySplitQuery();
        }
    }
}
