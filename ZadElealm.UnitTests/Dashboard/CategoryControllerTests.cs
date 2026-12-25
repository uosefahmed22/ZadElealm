using AdminDashboard.Controllers;
using AdminDashboard.Dto;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using ZadElealm.Core.Models;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class CategoryControllerTests : DashboardTestBase
{
    [Fact]
    public async Task Index_ListsCategoriesThatAreNotDeleted()
    {
        await SeedAsync();

        var result = await CreateController<CategoryController>(CreateServices()).Index();

        var category = Assert.Single(Assert.IsAssignableFrom<IEnumerable<DashboardCategoryDto>>(Assert.IsType<ViewResult>(result).Model));
        Assert.Equal((1, "الفقه", "وصف", "c.jpg"), (category.Id, category.Name, category.Description, category.ImageUrl));
    }

    [Fact]
    public async Task Edit_FillsTheFormWithoutTheStoredImage()
    {
        await SeedAsync();

        var result = await CreateController<CategoryController>(CreateServices()).Edit(1);

        var form = Assert.IsType<CreateCategoryDto>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal((1, "الفقه", "وصف"), (form.Id, form.Name, form.Description));
        Assert.Null(form.ImageUrl);
    }

    // Today a wrong id ends on the error page rather than a 404. Pinned as is and reported separately.
    [Fact]
    public async Task Edit_WhenMissing_Throws()
        => await Assert.ThrowsAnyAsync<Exception>(() => CreateController<CategoryController>(CreateServices()).Edit(99));

    private async Task SeedAsync()
    {
        DbContext.Categories.AddRange(
            new Category { Id = 1, Name = "الفقه", Description = "وصف", ImageUrl = "c.jpg" },
            new Category { Id = 2, Name = "محذوف", Description = "وصف", ImageUrl = "c.jpg", IsDeleted = true });
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
    }
}
