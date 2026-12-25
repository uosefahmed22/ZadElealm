using Microsoft.EntityFrameworkCore;
using ZadElealm.Core.Models;

namespace ZadElealm.Core.Specifications
{
    public class SpecificationEvaluator<T> where T : BaseEntity
    {
        // Rows with equal values have no fixed order in the database, so without the id a row could
        // appear on two pages and another on none.
        private static IQueryable<T> OrderWithTieBreaker(IOrderedQueryable<T> query, ISpecification<T> specification)
            => specification.IsPagingEnabled ? query.ThenBy(entity => entity.Id) : query;

        // How to create a query from a specification
        public static IQueryable<T> GetQuery(IQueryable<T> inputQuery, ISpecification<T> specification)
        {
            // 1. Check if the specification is null and throw an exception if it is
            if (specification == null)
            {
                throw new ArgumentNullException(nameof(specification));
            }

            // 2. Start with the input query
            var query = specification.ReadsRemovedRelations
                ? inputQuery.IgnoreQueryFilters().Where(entity => !entity.IsDeleted)
                : inputQuery;

            // 3. Apply the criteria from the specification if it exists
            if (specification.Criteria != null)
            {
                query = query.Where(specification.Criteria);
            }

            if (specification.OrderBy != null)
                query = OrderWithTieBreaker(query.OrderBy(specification.OrderBy), specification);

            if (specification.OrderByDescending != null)
                query = OrderWithTieBreaker(query.OrderByDescending(specification.OrderByDescending), specification);

            // Apply regular includes
            query = specification.Includes.Aggregate(query, (current, include) => current.Include(include));

            // Apply then includes
            query = specification.ThenIncludes.Aggregate(query, (current, include) => include(current));

            if (specification.IsSplitQuery)
            {
                query = query.AsSplitQuery();
            }
            // 4. If order by is specified apply it

            //6. Add pagination
            if (specification.IsPagingEnabled)
            {
                query = query.Skip(specification.Skip).Take(specification.Take);
            }

            // 8. Return the modified query
            return query;
        }
    }
}
