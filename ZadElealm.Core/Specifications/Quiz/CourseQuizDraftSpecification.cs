using ZadElealm.Core.Models;

namespace ZadElealm.Core.Specifications.Quiz;

public sealed class CourseQuizDraftSpecification : BaseSpecification<CourseQuizDraft>
{
    public CourseQuizDraftSpecification(int courseId) : base(draft => draft.CourseId == courseId)
    {
    }
}
