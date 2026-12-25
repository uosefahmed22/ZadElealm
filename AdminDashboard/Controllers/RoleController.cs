using AdminDashboard.Commands.RoleCommand;
using AdminDashboard.Models;
using AdminDashboard.Queries.RoleQuery;
using AdminDashboard.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminDashboard.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RoleController : Controller
    {
        private readonly IMediator _mediator;
        private readonly PrimaryAdminPolicy _primaryAdmin;

        public RoleController(IMediator mediator, PrimaryAdminPolicy primaryAdmin)
        {
            _mediator = mediator;
            _primaryAdmin = primaryAdmin;
        }

        [HttpPost]
        public async Task<IActionResult> Create(RoleFormViewModel model)
        {
            if (!ModelState.IsValid)
                return RedirectToAction(nameof(Index));

            if (!await _primaryAdmin.IsPrimaryAdminAccountAsync(User))
                return Deny("غير مسموح لك بإضافة أدوار للنظام.");

            var result = await _mediator.Send(new CreateRoleCommand { Name = model.Name });

            if (result.StatusCode == 200)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Index()
        {
            if (!await _primaryAdmin.IsPrimaryAdminAccountAsync(User))
                return Deny("غير مسموح لك بإدارة الأدوار في النظام.");

            var roles = await _mediator.Send(new GetRolesQuery());
            return View(roles);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            if (!await _primaryAdmin.IsPrimaryAdminAccountAsync(User))
                return Deny("غير مسموح لك بحذف الأدوار من النظام.");

            var result = await _mediator.Send(new DeleteRoleCommand { Id = id });

            if (result.StatusCode == 200)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Update(string id)
        {
            if (!await _primaryAdmin.IsPrimaryAdminAccountAsync(User))
                return Deny("غير مسموح لك بتعديل الأدوار في النظام.");

            var role = await _mediator.Send(new GetRoleByIdQuery { Id = id });
            if (role == null)
            {
                TempData["ErrorMessage"] = "الدور غير موجود!";
                return RedirectToAction(nameof(Index));
            }

            var mappedRole = new RoleViewModel
            {
                Name = role.Name
            };

            return View(mappedRole);
        }

        [HttpPost]
        public async Task<IActionResult> Update(string id, RoleViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (!await _primaryAdmin.IsPrimaryAdminAccountAsync(User))
                return Deny("غير مسموح لك بتعديل الأدوار في النظام.");

            var result = await _mediator.Send(new UpdateRoleCommand
            {
                Id = id,
                Name = model.Name
            });

            if (result.StatusCode == 200)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = result.Message;
            return View(model);
        }

        private IActionResult Deny(string message)
        {
            TempData["ErrorMessage"] = message;
            return RedirectToAction("AccessDenied", "Admin");
        }
    }
}
