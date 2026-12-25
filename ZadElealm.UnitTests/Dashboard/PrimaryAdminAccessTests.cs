using System.Security.Claims;
using AdminDashboard.Controllers;
using AdminDashboard.Dto;
using AdminDashboard.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.UnitTests.Dashboard;

/// <summary>Pins who may do what, and exactly what a login writes to the cookie.</summary>
public sealed class PrimaryAdminAccessTests : DashboardTestBase
{
    [Fact]
    public async Task Login_SignsInWithNameEmailAndRolesOnTheCookieScheme()
    {
        var authentication = new Mock<IAuthenticationService>();
        ClaimsPrincipal? signedIn = null;
        authentication
            .Setup(service => service.SignInAsync(
                It.IsAny<HttpContext>(), "Cookies", It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, ClaimsPrincipal, AuthenticationProperties>((_, _, principal, _) => signedIn = principal)
            .Returns(Task.CompletedTask);
        var services = CreateServices(collection => collection.AddSingleton(authentication.Object));
        await CreateAdminAsync(services, "primary", "primary@test.com");

        var result = await CreateController<AdminController>(services)
            .Login(new LoginDTO { Email = "primary@test.com", Password = "password-1" }, CancellationToken.None);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(("Index", "Home"), (redirect.ActionName, redirect.ControllerName));
        Assert.NotNull(signedIn);
        Assert.Equal("Cookies", signedIn.Identity!.AuthenticationType);
        Assert.Equal(
            [
                (ClaimTypes.Name, "primary@test.com"),
                (ClaimTypes.Email, "primary@test.com"),
                (ClaimTypes.Role, "Admin")
            ],
            signedIn.Claims.Select(claim => (claim.Type, claim.Value)));
    }

    [Theory]
    [InlineData("primary@test.com", true)]
    [InlineData("PRIMARY@test.com", true)]
    [InlineData("second@test.com", false)]
    [InlineData(null, false)]
    public async Task AdminAndUserPages_CompareTheCookieEmailIgnoringCase(string? email, bool allowed)
    {
        var services = CreateServices();
        await CreateAdminAsync(services, "primary", "primary@test.com");
        var claims = email == null ? [new Claim(ClaimTypes.Role, "Admin")] : CookieClaims(email);

        var addAdmin = await CreateController<AdminController>(services, claims).AddAdmin(CancellationToken.None);
        var editUser = await CreateController<UserController>(services, claims).Edit("primary");

        Assert.Equal(allowed, addAdmin is ViewResult);
        Assert.Equal(allowed, editUser is ViewResult);
        if (!allowed)
        {
            Assert.Equal("AccessDenied", Assert.IsType<RedirectToActionResult>(addAdmin).ActionName);
            Assert.Equal("AccessDenied", Assert.IsType<RedirectToActionResult>(editUser).ActionName);
        }
    }

    [Fact]
    public async Task AddAdmin_WhenTheSignedInAccountNoLongerExists_ReturnsUnauthorized()
    {
        var services = CreateServices();

        var result = await CreateController<AdminController>(services, CookieClaims("primary@test.com"))
            .AddAdmin(new AdminDto { DisplayName = "جديد", Email = "new@test.com", Password = "password-1" }, CancellationToken.None);

        var response = Assert.IsType<ApiResponse>(Assert.IsType<UnauthorizedObjectResult>(result).Value);
        Assert.Equal((401, "المستخدم غير موجود"), (response.StatusCode, response.Message));
        Assert.Empty(DbContext.Users);
    }

    [Fact]
    public async Task AddAdmin_CreatesAConfirmedAdmin()
    {
        var services = CreateServices();
        await CreateAdminAsync(services, "primary", "primary@test.com");
        var controller = CreateController<AdminController>(services, CookieClaims("primary@test.com"));

        var result = await controller.AddAdmin(
            new AdminDto { DisplayName = "جديد", Email = "new@test.com", Password = "password-1" }, CancellationToken.None);

        Assert.Equal("User", Assert.IsType<RedirectToActionResult>(result).ControllerName);
        Assert.Equal("Admin user created successfully.", controller.TempData["SuccessMessage"]);
        var users = services.GetRequiredService<UserManager<AppUser>>();
        var admin = await users.FindByEmailAsync("new@test.com");
        Assert.True(admin!.EmailConfirmed);
        Assert.Equal(["Admin"], await users.GetRolesAsync(admin));
    }

    // The login cookie carries no account id, so role pages refuse even the primary admin today.
    // That is a known problem with its own fix; this test keeps a refactor from opening the pages by accident.
    [Fact]
    public async Task RolePages_RefuseTheCookieThatLoginWrites()
    {
        var services = CreateServices();
        await CreateAdminAsync(services, "primary", "primary@test.com");

        await AssertRolePagesDeniedAsync(services, CookieClaims("primary@test.com"));
    }

    [Theory]
    [InlineData("primary@test.com", true)]
    [InlineData("Primary@test.com", false)]
    [InlineData("second@test.com", false)]
    public async Task RolePages_CompareTheStoredEmailExactly(string storedEmail, bool allowed)
    {
        var services = CreateServices();
        await CreateAdminAsync(services, "account", storedEmail);
        Claim[] claims = [.. CookieClaims(storedEmail), new Claim(ClaimTypes.NameIdentifier, "account")];

        if (allowed)
            Assert.IsType<ViewResult>(await CreateController<RoleController>(services, claims).Index());
        else
            await AssertRolePagesDeniedAsync(services, claims);
    }

    private static async Task AssertRolePagesDeniedAsync(IServiceProvider services, Claim[] claims)
    {
        await AssertDeniedAsync("غير مسموح لك بإدارة الأدوار في النظام.", controller => controller.Index());
        await AssertDeniedAsync("غير مسموح لك بإضافة أدوار للنظام.", controller => controller.Create(new RoleFormViewModel { Name = "Teacher" }));
        await AssertDeniedAsync("غير مسموح لك بحذف الأدوار من النظام.", controller => controller.Delete("role"));
        await AssertDeniedAsync("غير مسموح لك بتعديل الأدوار في النظام.", controller => controller.Update("role"));
        await AssertDeniedAsync("غير مسموح لك بتعديل الأدوار في النظام.", controller => controller.Update("role", new RoleViewModel { Name = "Teacher" }));

        async Task AssertDeniedAsync(string message, Func<RoleController, Task<IActionResult>> action)
        {
            var controller = CreateController<RoleController>(services, claims);
            var redirect = Assert.IsType<RedirectToActionResult>(await action(controller));
            Assert.Equal(("AccessDenied", "Admin"), (redirect.ActionName, redirect.ControllerName));
            Assert.Equal(message, controller.TempData["ErrorMessage"]);
        }
    }

    private static Claim[] CookieClaims(string email) =>
    [
        new(ClaimTypes.Name, email),
        new(ClaimTypes.Email, email),
        new(ClaimTypes.Role, "Admin")
    ];

    private static async Task CreateAdminAsync(IServiceProvider services, string id, string email)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        await roles.CreateAsync(new IdentityRole("Admin"));
        var users = services.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { Id = id, Email = email, UserName = email, DisplayName = "مدير", EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, "password-1")).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "Admin")).Succeeded);
    }
}
