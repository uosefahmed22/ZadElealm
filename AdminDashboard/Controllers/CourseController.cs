using AdminDashboard.Commands.CourseCommand;
using AdminDashboard.Dto;
using AdminDashboard.Models;
using AdminDashboard.Queries.CategoryQuery;
using AdminDashboard.Queries.CourseQuery;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminDashboard.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CourseController : Controller
    {
        private readonly IMediator _mediator;

        public CourseController(IMediator mediator)
        {
            _mediator = mediator;
        }
        public async Task<IActionResult> Index(
            int page = 1,
            string? search = null,
            string? language = null,
            string? category = null,
            decimal? minimumRating = null)
        {
            var model = await _mediator.Send(new GetAllCoursesQuery
            {
                PageNumber = page,
                Search = search,
                Language = language,
                Category = category,
                MinimumRating = minimumRating
            });
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            try
            {
                var categories = await _mediator.Send(new GetAllCategoriesQuery());
                ViewBag.Categories = categories;

                return View(new PlaylistViewModel());
            }
            catch (Exception ex)
            {
                TempData["Error"] = "تعذر فتح صفحة إضافة الكورس. حاول مرة أخرى.";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create(PlaylistViewModel model)
        {
            if (!ModelState.IsValid)
                return await CreateFormAsync(model);

            var response = await _mediator.Send(new CreateCourseCommand(model));
            if (response.StatusCode == 200)
            {
                TempData["Success"] = response.Message;
                return RedirectToAction("Index");
            }

            ModelState.AddModelError("", response.Message);
            return await CreateFormAsync(model);
        }

        private async Task<IActionResult> CreateFormAsync(PlaylistViewModel model)
        {
            ViewBag.Categories = await _mediator.Send(new GetAllCategoriesQuery());
            return View(nameof(Create), model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var query = new GetCourseByIdQuery { Id = id };
            var model = await _mediator.Send(query);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(DashboardCourseDto model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var command = new UpdateCourseCommand
            {
                CourseDto = model
            };

            var result = await _mediator.Send(command);

            if (result.StatusCode == 404)
                return NotFound();

            if (result.StatusCode == 200)
            {
                TempData["Success"] = result.Message;
                return RedirectToAction("Index");
            }

            ModelState.AddModelError(string.Empty, result.Message ?? "تعذر حفظ الكورس.");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var command = new DeleteCourseCommand { Id = id };
            var result = await _mediator.Send(command);

            if (result)
            {
                TempData["Success"] = "تم حذف الكورس بنجاح.";
            }
            else
            {
                TempData["Error"] = "تعذر حذف الكورس.";
            }

            return RedirectToAction("Index");
        }
    }
}
