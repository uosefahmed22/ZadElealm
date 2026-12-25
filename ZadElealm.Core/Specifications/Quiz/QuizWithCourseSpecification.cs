namespace ZadElealm.Core.Specifications.Quiz
{
    public class QuizWithCourseSpecification : BaseSpecification<Core.Models.Quiz>
    {
        public QuizWithCourseSpecification(int courseId) : base(x => x.CourseId == courseId)
        {
            Includes.Add(q => q.Course);
        }
    }
}
