using AdminDashboard.Commands.CourseQuizCommand;
using AdminDashboard.Models;
using AdminDashboard.Queries.CourseQuizQuery;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Controllers;

/// <summary>Every button saves the form first, so nothing typed is lost when the step after it fails.</summary>
[Authorize(Roles = "Admin")]
public sealed class CourseQuizController : Controller
{
    private readonly IMediator _mediator;

    public CourseQuizController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Edit(int id)
    {
        var page = await _mediator.Send(new GetCourseQuizQuery { CourseId = id });
        return page == null ? NotFound() : View(page);
    }

    [HttpPost]
    public Task<IActionResult> Save(CourseQuizForm form)
        => SaveThen(form, () => Task.FromResult(new ApiResponse(200, "حُفظت المسودة. لا يراها الطلاب قبل النشر.")));

    [HttpPost]
    public Task<IActionResult> SuggestTopic(CourseQuizForm form)
        => SaveThen(form, () => _mediator.Send(new SuggestCourseQuizTopicCommand { CourseId = form.CourseId }));

    // Runs to its end even if the browser gives up waiting: the questions are then in the draft on the next visit.
    [HttpPost]
    public Task<IActionResult> WriteQuestions(CourseQuizForm form)
        => SaveThen(form, () => _mediator.Send(new WriteCourseQuizQuestionsCommand { CourseId = form.CourseId }));

    [HttpPost]
    public Task<IActionResult> Publish(CourseQuizForm form)
        => SaveThen(form, () => _mediator.Send(new PublishCourseQuizCommand { CourseId = form.CourseId, Reviewed = form.Reviewed }));

    private async Task<IActionResult> SaveThen(CourseQuizForm form, Func<Task<ApiResponse>> nextStep)
    {
        if (!ModelState.IsValid)
            return await ShowAgain(form);
        if (!await _mediator.Send(new SaveCourseQuizDraftCommand { Form = form }))
            return NotFound();

        var result = await nextStep();
        TempData[result.StatusCode == 200 ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Edit), new { id = form.CourseId });
    }

    private async Task<IActionResult> ShowAgain(CourseQuizForm form)
    {
        var page = await _mediator.Send(new GetCourseQuizQuery { CourseId = form.CourseId });
        if (page == null)
            return NotFound();

        page.Form = form;
        return View(nameof(Edit), page);
    }
}
