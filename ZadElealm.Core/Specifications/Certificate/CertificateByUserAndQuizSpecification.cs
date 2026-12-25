namespace ZadElealm.Core.Specifications.Certificate
{
    public class CertificateByUserAndQuizSpecification : BaseSpecification<Core.Models.Certificate>
    {
        public CertificateByUserAndQuizSpecification(string userId, int quizId)
            : base(c => c.UserId == userId && c.QuizId == quizId)
        {
            Includes.Add(c => c.Quiz);
            Includes.Add(c => c.Assessment);
            Includes.Add(c => c.User);
        }

        public CertificateByUserAndQuizSpecification(int certificateId)
            : base(c => c.Id == certificateId)
        {
            Includes.Add(c => c.User);
            Includes.Add(c => c.Quiz);
            Includes.Add(c => c.Assessment);
        }

        public CertificateByUserAndQuizSpecification(int certificateId, string userId)
            : base(c => c.Id == certificateId && c.UserId == userId)
        {
        }

        public CertificateByUserAndQuizSpecification(string userId)
           : base(c => c.UserId == userId)
        {
            Includes.Add(c => c.User);
            Includes.Add(c => c.Quiz);
            Includes.Add(c => c.Assessment);
            OrderByDescending = c => c.CreatedAt;
            IncludeRemovedRelations();
        }
    }
}
