using AdminDashboard.Commands.AdminCommand;
using AdminDashboard.Dto;
using AdminDashboard.Queries.AdminQuery;
using AdminDashboard.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace AdminDashboard.Controllers
{
    public class AdminController : Controller
    {
        private readonly IMediator _mediator;
        private readonly PrimaryAdminPolicy _primaryAdmin;
        private readonly AdminSignInService _signIn;

        public AdminController(
            IMediator mediator,
            PrimaryAdminPolicy primaryAdmin,
            AdminSignInService signIn)
        {
            _mediator = mediator;
            _primaryAdmin = primaryAdmin;
            _signIn = signIn;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Admin"))
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("admin-login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDTO model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var command = new LoginCommand
            {
                Email = model.Email,
                Password = model.Password
            };

            var result = await _mediator.Send(command, cancellationToken);

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", result.ErrorMessage);
                return View(model);
            }

            await _signIn.SignInAsync(HttpContext, result.User);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddAdmin(CancellationToken cancellationToken)
        {
            if (!_primaryAdmin.IsPrimaryAdmin(User))
                return RedirectToAction(nameof(AccessDenied));

            await UpdateStatsViewBag(cancellationToken);

            return View(new AdminDto());
        }

        [HttpPost]
        [Authorize(Roles = "Admin")] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAdmin(AdminDto model, CancellationToken cancellationToken)
        {
            if (!_primaryAdmin.IsPrimaryAdmin(User))
                return RedirectToAction(nameof(AccessDenied));

            if (!ModelState.IsValid)
            {
                await UpdateStatsViewBag(cancellationToken);
                return View(model);
            }

            var command = new AddAdminCommand
            {
                DisplayName = model.DisplayName,
                Email = model.Email,
                Password = model.Password,
                RequestedByEmail = User.FindFirstValue(ClaimTypes.Email)
            };

            var result = await _mediator.Send(command, cancellationToken);
            if (result.StatusCode == 401)
                return Unauthorized(result);

            if (result.StatusCode != 200)
            {
                ModelState.AddModelError("", result.Message ?? "An error occurred");
                await UpdateStatsViewBag(cancellationToken);
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message ?? "Administrator added successfully";
            return RedirectToAction("Index", "User");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signIn.SignOutAsync(HttpContext);
            return RedirectToAction("Login");
        }

        [HttpGet]
        [Authorize]
        public IActionResult AccessDenied() => View();

        private async Task UpdateStatsViewBag(CancellationToken cancellationToken)
        {
            var stats = await _mediator.Send(new GetAdminStatsQuery(), cancellationToken);
            ViewBag.AdminCount = stats.CurrentAdminCount;
            ViewBag.MaxAdminCount = stats.MaxAdminCount;
        }
    }
}
