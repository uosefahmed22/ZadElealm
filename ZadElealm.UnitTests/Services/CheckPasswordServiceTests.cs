using Microsoft.AspNetCore.Identity;
using Moq;
using Xunit;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Service.IdentityService;

namespace ZadElealm.UnitTests.Services;

public sealed class CheckPasswordServiceTests
{
    private const string Email = "student@example.test";
    private readonly Mock<UserManager<AppUser>> _userManager = new(
        Mock.Of<IUserStore<AppUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);

    [Theory]
    [InlineData("right", 200)]
    [InlineData("wrong", 400)]
    public async Task ThePassword_IsCheckedForTheGivenEmail(string password, int expectedStatus)
    {
        var user = new AppUser { Email = Email };
        _userManager.Setup(manager => manager.FindByEmailAsync(Email)).ReturnsAsync(user);
        _userManager.Setup(manager => manager.CheckPasswordAsync(user, "right")).ReturnsAsync(true);

        var response = await new CheckPasswordService(_userManager.Object).CheckPasswordAsync(Email, password);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task AMissingAccount_IsReportedWithoutCheckingAPassword()
    {
        var response = await new CheckPasswordService(_userManager.Object).CheckPasswordAsync(Email, "right");

        Assert.Equal(404, response.StatusCode);
        Assert.Equal("المستخدم غير موجود", response.Message);
        _userManager.Verify(manager => manager.CheckPasswordAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }
}
