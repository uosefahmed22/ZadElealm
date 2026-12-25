using Microsoft.EntityFrameworkCore;

namespace ZadElealm.Core.Specifications.Course
{
    public class CourseWithAllDataSpecification : BaseSpecification<Core.Models.Course>
    {
        public CourseWithAllDataSpecification(int courseId)
            : base(x => x.Id == courseId)
        {
            Includes.Add(x => x.Category);
            // Imported lessons all share order 0; the id keeps them in the order of the playlist. The student
            // app opens lessons one after the other, so an unstable order would lock the wrong ones.
            Includes.Add(x => x.Videos.OrderBy(v => v.OrderInCourse).ThenBy(v => v.Id));
            Includes.Add(x => x.Quizzes.OrderBy(q => q.CreatedAt));

            AddThenInclude(query => query
                .Include(c => c.Review)
                .ThenInclude(r => r.User));

            AddThenInclude(query => query
                .Include(c => c.Review)
                .ThenInclude(r => r.Replies));

            AddThenInclude(query => query
                .Include(c => c.Review)
                .ThenInclude(r => r.Likes));

            ApplySplitQuery();
        }
    }
}
