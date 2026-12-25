using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;
using ZadElealm.Apis.Accounts;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Apis.Dtos.Auth;
using ZadElealm.Apis.Handlers.AuthHandler;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Options;
using ZadElealm.Core.Service;

namespace ZadElealm.UnitTests.Handlers;

public sealed class RegisterCommandHandlerTests
{
    private readonly Mock<UserManager<AppUser>> _userManager = new(
        Mock.Of<IUserStore<AppUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
    private readonly Mock<RoleManager<IdentityRole>> _roleManager = new(
        Mock.Of<IRoleStore<IdentityRole>>(), null!, null!, null!, null!);
    private readonly Mock<ISendEmailService> _emailService = new();

    public RegisterCommandHandlerTests()
    {
        _roleManager.Setup(manager => manager.FindByNameAsync("User")).ReturnsAsync(new IdentityRole("User"));
        _userManager.Setup(manager => manager.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(manager => manager.AddToRoleAsync(It.IsAny<AppUser>(), "User"))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(manager => manager.GenerateEmailConfirmationTokenAsync(It.IsAny<AppUser>()))
            .ReturnsAsync("raw-token");
        _emailService.Setup(service => service.SendEmailAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiDataResponse(200));
    }

    [Fact]
    public async Task Register_CreatesTheStudentWithTheRoleAndTheWholeEmailAsUserName()
    {
        AppUser? created = null;
        _userManager.Setup(manager => manager.CreateAsync(It.IsAny<AppUser>(), "Password123"))
            .Callback<AppUser, string>((user, _) => created = user)
            .ReturnsAsync(IdentityResult.Success);

        var response = await RegisterAsync();

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("طالب", created!.DisplayName);
        Assert.Equal("student@example.test", created.Email);
        Assert.Equal("student@example.test", created.UserName);
        _userManager.Verify(manager => manager.AddToRoleAsync(created, "User"), Times.Once);
        _roleManager.Verify(manager => manager.CreateAsync(It.IsAny<IdentityRole>()), Times.Never);
        _userManager.Verify(manager => manager.DeleteAsync(It.IsAny<AppUser>()), Times.Never);
    }

    [Fact]
    public async Task Register_WhenTheRoleIsMissingAndCannotBeCreated_Returns500BeforeCreatingTheUser()
    {
        _roleManager.Setup(manager => manager.FindByNameAsync("User")).ReturnsAsync((IdentityRole?)null);
        _roleManager.Setup(manager => manager.CreateAsync(It.IsAny<IdentityRole>()))
            .ReturnsAsync(IdentityResult.Failed());

        var response = await RegisterAsync();

        Assert.Equal(500, response.StatusCode);
        Assert.Equal("فشل في إنشاء الدور", response.Message);
        _userManager.Verify(
            manager => manager.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Register_WhenIdentityRejectsTheUser_Returns400WithTheReasons()
    {
        _userManager.Setup(manager => manager.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError { Description = "first" },
                new IdentityError { Description = "second" }));

        var response = await RegisterAsync();

        Assert.Equal(400, response.StatusCode);
        Assert.Equal("فشل في إنشاء الحساب: first, second", response.Message);
        _userManager.Verify(manager => manager.DeleteAsync(It.IsAny<AppUser>()), Times.Never);
    }

    [Fact]
    public async Task Register_WhenTheRoleCannotBeAssigned_RemovesTheUserWithoutSendingEmail()
    {
        _userManager.Setup(manager => manager.AddToRoleAsync(It.IsAny<AppUser>(), "User"))
            .ReturnsAsync(IdentityResult.Failed());

        var response = await RegisterAsync();

        Assert.Equal(400, response.StatusCode);
        Assert.Equal("فشل في إضافة المستخدم إلى الدور", response.Message);
        _userManager.Verify(manager => manager.DeleteAsync(It.IsAny<AppUser>()), Times.Once);
        _emailService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Register_WhenTheEmailFails_RemovesTheUser()
    {
        _emailService.Setup(service => service.SendEmailAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiDataResponse(503));

        var response = await RegisterAsync();

        Assert.Equal(500, response.StatusCode);
        Assert.Equal("فشل في إرسال البريد الإلكتروني للتأكيد", response.Message);
        _userManager.Verify(manager => manager.DeleteAsync(It.IsAny<AppUser>()), Times.Once);
    }

    private Task<ApiResponse> RegisterAsync()
        => CreateHandler().Handle(
            new RegisterCommand(new RegisterDTO
            {
                DisplayName = "طالب",
                Email = "student@example.test",
                Password = "Password123"
            }),
            CancellationToken.None);

    private RegisterCommandHandler CreateHandler()
        => new(
            _userManager.Object,
            new StudentAccountCreator(_userManager.Object, _roleManager.Object),
            new ConfirmationEmailSender(
                _userManager.Object,
                _emailService.Object,
                new ConfirmationLinkFactory(Options.Create(new AppUrlOptions()))),
            Mock.Of<IClosedAccountLookup>());
}
