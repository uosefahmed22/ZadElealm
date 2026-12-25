using Moq;
using Xunit;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using AdminDashboard.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using AdminDashboard.Options;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Repository.Repositories;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Repository.Data.Datbases;

namespace ZadElealm.UnitTests.Dashboard
{
    public class DashboardTestBase : IDisposable
    {
        protected readonly AppDbContext DbContext;

        protected DashboardTestBase()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            DbContext = new AppDbContext(options);
        }

        protected static UserManager<AppUser> CreateUserManagerMock(AppUser? primaryAdmin = null, bool emailConfirmed = true)
        {
            var userManager = new Mock<UserManager<AppUser>>(
                new Mock<IUserStore<AppUser>>().Object,
                null, null, null, null, null, null, null, null);

            if (primaryAdmin != null)
            {
                var confirmed = emailConfirmed ? primaryAdmin : Clone(primaryAdmin, false);
                userManager.Setup(u => u.FindByEmailAsync(primaryAdmin.Email!)).ReturnsAsync(confirmed);
            }
            else
            {
                userManager.Setup(u => u.FindByEmailAsync(It.IsAny<string>()))
                    .ReturnsAsync((AppUser)null!);
            }

            return userManager.Object;
        }

        private static AppUser Clone(AppUser source, bool emailConfirmed)
            => new AppUser { Id = source.Id, Email = source.Email, EmailConfirmed = false };

        protected static IOptionsSnapshot<AdminSettings> BuildAdminSettings(int maxAdminCount = 10)
        {
            var settings = new AdminSettings
            {
                PrimaryAdminEmail = "primary@test.com",
                MaxAdminCount = maxAdminCount
            };
            return Mock.Of<IOptionsSnapshot<AdminSettings>>(snapshot => snapshot.Value == settings);
        }

        // The dashboard's own registrations over the in-memory database, so controller tests cover the
        // whole request path and the wiring. Nothing here reaches SQL Server or an external service.
        protected IServiceProvider CreateServices(Action<IServiceCollection>? configureServices = null)
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminSettings:PrimaryAdminEmail"] = "primary@test.com",
                    ["ConnectionStrings:DefaultConnection"] = "Server=unused.invalid",
                    ["CloudinarySetting:CloudName"] = "test"
                })
                .Build();
            var services = new ServiceCollection()
                .AddLogging()
                .AddSingleton<IConfiguration>(configuration)
                .ConfigureApplicationServices(configuration);
            services.RemoveAll<AppDbContext>();
            services.AddSingleton(DbContext);
            services.AddSingleton<IUnitOfWork>(new UnitOfWork(DbContext));
            services.RemoveAll<ISendEmailService>();
            services.RemoveAll<IImageService>();
            configureServices?.Invoke(services);
            return services.BuildServiceProvider();
        }

        protected static TController CreateController<TController>(IServiceProvider services, params Claim[] claims)
            where TController : Controller
        {
            var controller = ActivatorUtilities.CreateInstance<TController>(services);
            var identity = claims.Length == 0 ? new ClaimsIdentity() : new ClaimsIdentity(claims, "Cookies");
            var httpContext = new DefaultHttpContext { RequestServices = services, User = new ClaimsPrincipal(identity) };
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
            controller.Url = Mock.Of<IUrlHelper>();
            return controller;
        }

        public void Dispose() => DbContext.Dispose();
    }
}
