using ZadElealm.Core.Models;

namespace ZadElealm.Core.Specifications
{
    public class ProgressWithQuizSpecification : BaseSpecification<Progress>
    {
        public ProgressWithQuizSpecification(string userId, bool isCompleted) : base(x => x.AppUserId == userId && x.IsCompleted == isCompleted)
        {
            Includes.Add(x => x.Quiz);
            IncludeRemovedRelations();
        }
    }
}
