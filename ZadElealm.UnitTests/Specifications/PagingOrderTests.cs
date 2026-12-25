using Microsoft.EntityFrameworkCore;
using Xunit;
using ZadElealm.Core.Models;
using ZadElealm.Core.Specifications;
using ZadElealm.Core.Specifications.Course;
using ZadElealm.Repository.Data.Datbases;

namespace ZadElealm.UnitTests.Specifications;

public sealed class PagingOrderTests
{
    [Fact]
    public void CoursesWithTheSameRating_KeepOneOrderAcrossPages()
    {
        using var dbContext = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused").Options);
        var page = new CategoryWithCoursesSpecification(new CourseSpecParams { SortBy = "rating", SortDirection = "desc", PageNumber = 2 });

        var sql = SpecificationEvaluator<Course>.GetQuery(dbContext.Courses, page).ToQueryString();

        Assert.True(System.Text.RegularExpressions.Regex.IsMatch(sql, @"ORDER BY \[\w+\]\.\[rating\] DESC, \[\w+\]\.\[Id\]"), sql);
    }
}
