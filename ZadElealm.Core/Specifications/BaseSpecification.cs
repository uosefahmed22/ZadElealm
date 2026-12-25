using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;
using ZadElealm.Core.Models;

namespace ZadElealm.Core.Specifications
{
    public class BaseSpecification<T> : ISpecification<T> where T : BaseEntity
    {
        public Expression<Func<T, bool>> Criteria { get; set; }
        public List<Expression<Func<T, object>>> Includes { get; set; } = new List<Expression<Func<T, object>>>();
        public List<Func<IQueryable<T>, IIncludableQueryable<T, object>>> ThenIncludes { get; set; } =
            new List<Func<IQueryable<T>, IIncludableQueryable<T, object>>>();

        public Expression<Func<T, object>> OrderBy { get; set; }
        public Expression<Func<T, object>> OrderByDescending { get; set; }
        public int Take { get; set; }
        public int Skip { get; set; }
        public bool IsPagingEnabled { get; set; }
        public bool IsSplitQuery { get; private set; }
        public bool ReadsRemovedRelations { get; private set; }

        public BaseSpecification()
        {
        }

        public BaseSpecification(Expression<Func<T, bool>> criteria)
        {
            Criteria = criteria;
        }

        protected void AddThenInclude(Func<IQueryable<T>, IIncludableQueryable<T, object>> thenIncludeExpression)
        {
            ThenIncludes.Add(thenIncludeExpression);
        }
        protected void ApplySplitQuery()
        {
            IsSplitQuery = true;
        }
        /// <summary>
        /// Also reads related rows that were removed since. For what a student earned, which outlives the quiz it
        /// was earned in. Removed rows of the entity itself stay hidden.
        /// </summary>
        protected void IncludeRemovedRelations()
        {
            ReadsRemovedRelations = true;
        }
        public void AddOrderBy(Expression<Func<T, object>> orderBy)
        {
            OrderBy = orderBy;
        }
        public void AddOrderByDescending(Expression<Func<T, object>> orderByDesc)
        {
            OrderByDescending = orderByDesc;
        }
        public void ApplyPagination(int skip, int take)
        {
            Skip = skip;
            Take = take;
            IsPagingEnabled = true;
        }
    }
}
