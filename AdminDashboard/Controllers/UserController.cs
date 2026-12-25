using AdminDashboard.Commands.UserCommand;
using AdminDashboard.Models;
using AdminDashboard.Queries.UserQuery;
using AdminDashboard.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminDashboard.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly IMediator _mediator;
        private readonly PrimaryAdminPolicy _primaryAdmin;

        public UserController(IMediator mediator, PrimaryAdminPolicy primaryAdmin)
        {
            _mediator = mediator;
            _primaryAdmin = primaryAdmin;
        }
        public async Task<IActionResult> Index()
        {
            var users = await _mediator.Send(new GetAllUsersQuery());
            if (users == null)
            {
                TempData["ErrorMessage"] = "No users found!";
                return View(new List<UserViewModel>());
            }
            return View(users);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!_primaryAdmin.IsPrimaryAdmin(User))
                return RedirectToAction("AccessDenied", "Admin");

            return await EditFormAsync(id);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(UserRolesViewModel model)
        {
            if (!_primaryAdmin.IsPrimaryAdmin(User))
                return RedirectToAction("AccessDenied", "Admin");

            if (!ModelState.IsValid)
                return await EditFormAsync(model.UserId);

            var command = new UpdateUserRolesCommand { Model = model };
            var result = await _mediator.Send(command);

            if (!result.StatusCode.Equals(200))
            {
                ModelState.AddModelError(string.Empty, "Failed to update user roles!");
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        // Loads the stored user again, so an incomplete form still shows every role. What was typed is kept.
        private async Task<IActionResult> EditFormAsync(string id)
        {
            var user = await _mediator.Send(new GetUserForEditQuery { UserId = id });
            return user == null ? NotFound() : View(nameof(Edit), user);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var command = new DeleteUserCommand { UserId = id };
            var result = await _mediator.Send(command);

            if (!result.StatusCode.Equals(200))
            {
                TempData["ErrorMessage"] = result.Message;
            }
            var users = await _mediator.Send(new GetAllUsersQuery());
            return View("Index", users);
        }
    }
}
