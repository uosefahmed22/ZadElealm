using Microsoft.EntityFrameworkCore;

namespace ZadElealm.Core.Specifications.Favorite
{
    public class FavoriteSpecification : BaseSpecification<Core.Models.Favorite>
    {
        public FavoriteSpecification(string userId, int courseId)
            : base(f => f.AppUserId == userId && f.CourseId == courseId)
        {
        }

        public FavoriteSpecification(string userId)
         : base(f => f.AppUserId == userId)
        {
            AddThenInclude(query => query
                .Include(favorite => favorite.Course)
                .ThenInclude(course => course.Category));

            OrderByDescending = f => f.CreatedAt;
        }
    }
}
