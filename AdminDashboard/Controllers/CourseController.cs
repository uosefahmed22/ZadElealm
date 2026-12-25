using AdminDashboard.Commands.CourseCommand;
using AdminDashboard.Commands.CourseQuizCommand;
using AdminDashboard.Dto;
using AdminDashboard.Models;
using AdminDashboard.Queries.CategoryQuery;
using AdminDashboard.Queries.CourseQuery;
using AdminDashboard.Queries.CourseQuizQuery;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Core.Models;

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
                if (model.WantsQuiz && response.Data is Course course)
                    return await GoOnToQuizAsync(course.Id, model.QuizTopic, response.Message);

                TempData["Success"] = response.Message;
                return RedirectToAction("Index");
            }

            ModelState.AddModelError("", response.Message);
            return await CreateFormAsync(model);
        }

        // The questions are written from the course's own page: they take minutes, and by then the course must be
        // safely there, or a page that gives up waiting would lead to importing it twice.
        private async Task<IActionResult> GoOnToQuizAsync(int courseId, string? topic, string? message)
        {
            await _mediator.Send(new SaveCourseQuizDraftCommand
            {
                Form = new CourseQuizForm { CourseId = courseId, Topic = topic }
            });
            TempData["QuizSuccess"] = message;
            TempData["StartQuiz"] = true;
            return RedirectToAction(nameof(Edit), null, new { id = courseId }, "quiz");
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

            return await EditFormAsync(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(DashboardCourseDto model)
        {
            if (!ModelState.IsValid)
            {
                return await EditFormAsync(model);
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
            return await EditFormAsync(model);
        }

        private async Task<IActionResult> EditFormAsync(DashboardCourseDto model)
        {
            var quiz = await _mediator.Send(new GetCourseQuizQuery { CourseId = model.Id });
            if (quiz == null)
                return NotFound();

            ViewBag.Quiz = quiz;
            return View(nameof(Edit), model);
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
