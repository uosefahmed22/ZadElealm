using ZadElealm.Core.Repositories;
using Xunit;
using Microsoft.AspNetCore.Identity;
using Moq;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Apis.Handlers.AuthHandler;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.UnitTests.Handlers
{
    public class DeleteAccountCommandHandlerTests
    {
        private static UserManager<AppUser> CreateUserManagerMock()
        {
            return new Mock<UserManager<AppUser>>(
                new Mock<IUserStore<AppUser>>().Object,
                null, null, null, null, null, null, null, null).Object;
        }

        [Fact]
        public async Task Handle_WhenUserNotFound_Returns404()
        {
            var userManager = CreateUserManagerMock();
            Mock.Get(userManager)
                .Setup(u => u.FindByIdAsync("missing"))
                .ReturnsAsync((AppUser)null!);

            var handler = new DeleteAccountCommandHandler(userManager, Mock.Of<IRefreshTokenRepository>());

            var result = await handler.Handle(
                new DeleteAccountCommand("missing", "Password123"), CancellationToken.None);

            Assert.Equal(404, result.StatusCode);
        }

        [Fact]
        public async Task Handle_WhenPasswordIsWrong_Returns400_AndDoesNotDelete()
        {
            var userManager = CreateUserManagerMock();
            var user = new AppUser { Id = "user-1", Email = "user@test.com", IsDeleted = false };

            var mock = Mock.Get(userManager);
            mock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            mock.Setup(u => u.CheckPasswordAsync(user, "WrongPassword")).ReturnsAsync(false);

            var handler = new DeleteAccountCommandHandler(userManager, Mock.Of<IRefreshTokenRepository>());

            var result = await handler.Handle(
                new DeleteAccountCommand("user-1", "WrongPassword"), CancellationToken.None);

            Assert.Equal(400, result.StatusCode);
            Assert.False(user.IsDeleted);
            mock.Verify(u => u.UpdateAsync(It.IsAny<AppUser>()), Times.Never);
        }

        [Fact]
        public async Task Handle_WhenPasswordIsMissing_Returns400()
        {
            var userManager = CreateUserManagerMock();
            var user = new AppUser { Id = "user-1", Email = "user@test.com", IsDeleted = false };

            var mock = Mock.Get(userManager);
            mock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);

            var handler = new DeleteAccountCommandHandler(userManager, Mock.Of<IRefreshTokenRepository>());

            var result = await handler.Handle(
                new DeleteAccountCommand("user-1", ""), CancellationToken.None);

            Assert.Equal(400, result.StatusCode);
            Assert.False(user.IsDeleted);
        }

        [Fact]
        public async Task Handle_WhenPasswordIsCorrect_SoftDeletesAndReturns200()
        {
            var userManager = CreateUserManagerMock();
            var user = new AppUser { Id = "user-1", Email = "user@test.com", IsDeleted = false };

            var mock = Mock.Get(userManager);
            mock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            mock.Setup(u => u.CheckPasswordAsync(user, "CorrectPassword")).ReturnsAsync(true);
            mock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var handler = new DeleteAccountCommandHandler(userManager, Mock.Of<IRefreshTokenRepository>());

            var result = await handler.Handle(
                new DeleteAccountCommand("user-1", "CorrectPassword"), CancellationToken.None);

            Assert.Equal(200, result.StatusCode);
            Assert.True(user.IsDeleted);
            mock.Verify(u => u.UpdateAsync(user), Times.Once);
        }
    }
}
