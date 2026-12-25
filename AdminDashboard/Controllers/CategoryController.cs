using AdminDashboard.Commands.CategoryCommand;
using AdminDashboard.Dto;
using AdminDashboard.Queries.CategoryQuery;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller
    {
        private readonly IMediator _mediator;

        public CategoryController(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<IActionResult> Index()
        {
            var query = new GetAllCategoriesQuery();
            var categories = await _mediator.Send(query);
            return View(categories);
        }

        public IActionResult Create()
        {
            return View(new CreateCategoryDto());
        }
        [HttpPost]
        public async Task<IActionResult> Create(CreateCategoryDto model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var command = new CreateCategoryCommand
            {
                Name = model.Name,
                Description = model.Description,
                ImageUrl = model.ImageUrl
            };

            var result = await _mediator.Send(command);

            return Finish(result, model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var query = new GetCategoryByIdQuery { Id = id };
            var category = await _mediator.Send(query);
            return category == null ? NotFound() : View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(CreateCategoryDto model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var command = new UpdateCategoryCommand
            {
                Id = model.Id,
                Name = model.Name,
                Description = model.Description,
                ImageUrl = model.ImageUrl
            };

            var result = await _mediator.Send(command);

            return result.StatusCode == 404 ? NotFound() : Finish(result, model);
        }

        private IActionResult Finish(ApiResponse result, CreateCategoryDto model)
        {
            if (result.StatusCode != 200)
            {
                ModelState.AddModelError(string.Empty, result.Message ?? "تعذر حفظ التصنيف.");
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var query = new DeleteCategoryCommand(id);
            var result = await _mediator.Send(query);

            TempData[result.StatusCode == 200 ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction("Index");
        }
    }
}
