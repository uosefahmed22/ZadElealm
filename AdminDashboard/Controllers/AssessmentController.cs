using AdminDashboard.Commands.AssessmentCommand;
using AdminDashboard.Queries.AssessmentQuery;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminDashboard.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AssessmentController : Controller
{
    private readonly IMediator _mediator;

    public AssessmentController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
        => View(await _mediator.Send(new GetAllAssessmentsQuery()));

    public async Task<IActionResult> Details(int id)
    {
        var assessment = await _mediator.Send(new GetAssessmentDetailsQuery { Id = id });
        return assessment == null ? NotFound() : View(assessment);
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var isActive = await _mediator.Send(new ToggleAssessmentCommand { Id = id });
        if (isActive == null)
            return NotFound();

        TempData["Success"] = isActive.Value
            ? "تم تفعيل الاختبار للطلاب."
            : "تم إيقاف الاختبار عن الطلاب.";
        return RedirectToAction(nameof(Index));
    }
}
