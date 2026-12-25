using System.Security.Claims;
using AdminDashboard.Controllers;
using AdminDashboard.Dto;
using AdminDashboard.Models;
using AdminDashboard.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.UnitTests.Dashboard;

/// <summary>One wrong click in the dashboard must not erase students' work or lock the owner out.</summary>
public sealed class DashboardSafetyTests : DashboardTestBase
{
    private const string PrimaryEmail = "primary@test.com";

    [Fact]
    public async Task DeletingACourse_HidesItAndKeepsItsRecords()
    {
        await SeedContentAsync();

        await CreateController<CourseController>(CreateServices()).Delete(1);

        DbContext.ChangeTracker.Clear();
        Assert.Empty(DbContext.Courses);
        Assert.True((await DbContext.Courses.IgnoreQueryFilters().SingleAsync()).IsDeleted);
    }

    [Fact]
    public async Task DeletingACategoryThatHasCourses_IsRefusedWithAReason()
    {
        await SeedContentAsync();
        var controller = CreateController<CategoryController>(CreateServices());

        await controller.Delete(1);

        DbContext.ChangeTracker.Clear();
        Assert.True(await DbContext.Categories.AnyAsync(category => category.Id == 1));
        Assert.NotNull(controller.TempData["ErrorMessage"]);
    }

    [Fact]
    public async Task DeletingAnEmptyCategory_HidesIt()
    {
        await SeedContentAsync();

        await CreateController<CategoryController>(CreateServices()).Delete(2);

        DbContext.ChangeTracker.Clear();
        Assert.False(await DbContext.Categories.AnyAsync(category => category.Id == 2));
        Assert.True((await DbContext.Categories.IgnoreQueryFilters().SingleAsync(category => category.Id == 2)).IsDeleted);
    }

    [Fact]
    public async Task WhenAnImageCannotBeUploaded_NothingIsSavedAndTheReasonIsShown()
    {
        await SeedContentAsync();
        var services = CreateServices(AddFailingImages);
        var categories = CreateController<CategoryController>(services);
        var courses = CreateController<CourseController>(services);

        var editCategory = await categories.Edit(new CreateCategoryDto { Id = 1, Name = "جديد", Description = "وصف", ImageUrl = Mock.Of<IFormFile>() });
        var editCourse = await courses.Edit(new DashboardCourseDto { Id = 1, Name = "جديد", Description = "وصف", Author = "شيخ", CourseLanguage = "العربي", formFile = Mock.Of<IFormFile>() });
        var createCategory = await CreateController<CategoryController>(services)
            .Create(new CreateCategoryDto { Name = "ثالث", Description = "وصف", ImageUrl = Mock.Of<IFormFile>() });
        var createWithoutImage = await CreateController<CategoryController>(services)
            .Create(new CreateCategoryDto { Name = "ثالث", Description = "وصف" });

        Assert.All([editCategory, editCourse, createCategory, createWithoutImage], result =>
            Assert.Equal(1, Assert.IsType<ViewResult>(result).ViewData.ModelState.ErrorCount));
        DbContext.ChangeTracker.Clear();
        Assert.Equal(2, await DbContext.Categories.CountAsync());
        Assert.Equal(("الفقه", "c.jpg"), await DbContext.Categories.Where(item => item.Id == 1).Select(item => ValueTuple.Create(item.Name, item.ImageUrl)).SingleAsync());
        Assert.Equal(("كورس", "course.jpg"), await DbContext.Courses.Select(item => ValueTuple.Create(item.Name, item.ImageUrl)).SingleAsync());
    }

    [Fact]
    public async Task DeletingAUser_ClosesTheAccountAndKeepsItsRecords()
    {
        var services = CreateServices();
        await CreateUserAsync(services, "student", "student@test.com");
        var controller = CreateController<UserController>(services, Cookie(PrimaryEmail));

        Assert.IsType<RedirectToActionResult>(await controller.Delete("student"));

        DbContext.ChangeTracker.Clear();
        var user = await DbContext.Users.IgnoreQueryFilters().SingleAsync();
        Assert.True(user.IsDeleted);
        Assert.NotNull(user.DeletedAt);

        // The list shows closed accounts too, so their delete button can be pressed again.
        await controller.Delete("student");
        Assert.NotNull(controller.TempData["ErrorMessage"]);
    }

    [Fact]
    public async Task TheAdminLimit_StopsBothWaysOfAddingAnAdmin()
    {
        var services = CreateServices(collection => collection.PostConfigure<AdminSettings>(settings => settings.MaxAdminCount = 1));
        await CreateUserAsync(services, "primary", PrimaryEmail, "Admin");
        await CreateUserAsync(services, "student", "student@test.com");

        var added = await CreateController<AdminController>(services, Cookie(PrimaryEmail)).AddAdmin(
            new AdminDto { DisplayName = "جديد", Email = "new@test.com", Password = "password-1" }, CancellationToken.None);
        var promoted = await CreateController<UserController>(services, Cookie(PrimaryEmail)).Edit(Form("student", isAdmin: true));

        Assert.IsType<ViewResult>(added);
        Assert.IsType<ViewResult>(promoted);
        Assert.Equal(1, await DbContext.UserRoles.CountAsync());
        Assert.Equal(2, await DbContext.Users.CountAsync());
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task ThePrimaryAdmin_CannotBeSwitchedOffOrLoseTheRole(bool isDeleted, bool isAdmin)
    {
        var services = CreateServices();
        await CreateUserAsync(services, "primary", PrimaryEmail, "Admin");
        var form = Form("primary", isAdmin);
        form.IsDeleted = isDeleted;

        var result = await CreateController<UserController>(services, Cookie(PrimaryEmail)).Edit(form);

        Assert.IsType<ViewResult>(result);
        DbContext.ChangeTracker.Clear();
        Assert.False((await DbContext.Users.IgnoreQueryFilters().SingleAsync()).IsDeleted);
        Assert.Equal(1, await DbContext.UserRoles.CountAsync());
    }

    [Theory]
    [InlineData("nothing", true)]
    [InlineData("role", false)]
    [InlineData("closed", false)]
    [InlineData("password", false)]
    public async Task AnOpenDashboardSession_EndsWhenTheAccountIsNoLongerAnAdmin(string change, bool staysSignedIn)
    {
        var authentication = new Mock<IAuthenticationService>();
        ClaimsPrincipal? signedIn = null;
        authentication
            .Setup(service => service.SignInAsync(
                It.IsAny<HttpContext>(), "Cookies", It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, ClaimsPrincipal, AuthenticationProperties>((_, _, principal, _) => signedIn = principal)
            .Returns(Task.CompletedTask);
        var services = CreateServices(collection => collection.AddSingleton(authentication.Object));
        await CreateUserAsync(services, "second", "second@test.com", "Admin");
        await CreateController<AdminController>(services)
            .Login(new LoginDTO { Email = "second@test.com", Password = "password-1" }, CancellationToken.None);

        var users = services.GetRequiredService<UserManager<AppUser>>();
        var user = (await users.FindByIdAsync("second"))!;
        if (change == "role")
            await users.RemoveFromRoleAsync(user, "Admin");
        if (change == "password")
            await users.ChangePasswordAsync(user, "password-1", "password-2");
        if (change == "closed")
        {
            user.IsDeleted = true;
            await users.UpdateAsync(user);
        }
        DbContext.ChangeTracker.Clear();

        var options = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get("Cookies");
        var context = new CookieValidatePrincipalContext(
            new DefaultHttpContext { RequestServices = services },
            new AuthenticationScheme("Cookies", null, typeof(CookieAuthenticationHandler)),
            options,
            new AuthenticationTicket(signedIn!, "Cookies"));
        await options.Events.ValidatePrincipal(context);

        Assert.Equal(staysSignedIn, context.Principal != null);
    }

    private static void AddFailingImages(IServiceCollection services)
    {
        var images = new Mock<IImageService>();
        images.Setup(service => service.UploadImageAsync(It.IsAny<IFormFile>()))
            .ReturnsAsync(new ApiDataResponse(400, null, "امتداد الملف غير مدعوم"));
        services.AddSingleton(images.Object);
    }

    private static UserRolesViewModel Form(string id, bool isAdmin) => new()
    {
        UserId = id,
        UserName = "اسم",
        IsConfirmed = true,
        Roles = [new RoleViewModel { Id = "Admin", Name = "Admin", IsSelected = isAdmin }]
    };

    private static Claim[] Cookie(string email) =>
        [new(ClaimTypes.Name, email), new(ClaimTypes.Email, email), new(ClaimTypes.Role, "Admin")];

    private static async Task CreateUserAsync(IServiceProvider services, string id, string email, string? role = null)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync("Admin"))
            await roles.CreateAsync(new IdentityRole("Admin"));

        var users = services.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { Id = id, Email = email, UserName = email, DisplayName = "اسم", EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, "password-1")).Succeeded);
        if (role != null)
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
    }

    private async Task SeedContentAsync()
    {
        DbContext.Categories.AddRange(
            new Category { Id = 1, Name = "الفقه", Description = "وصف", ImageUrl = "c.jpg" },
            new Category { Id = 2, Name = "فارغ", Description = "وصف", ImageUrl = "c.jpg" });
        DbContext.Courses.Add(new Course
        {
            Id = 1, Name = "كورس", Description = "وصف", Author = "شيخ", CourseLanguage = "العربي", ImageUrl = "course.jpg", CategoryId = 1
        });
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
    }
}
