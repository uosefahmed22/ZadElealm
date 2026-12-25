using AdminDashboard.Commands.CourseQuizCommand;
using AdminDashboard.Models;
using AdminDashboard.Queries.CourseQuizQuery;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Localization;

namespace AdminDashboard.Controllers;

/// <summary>
/// The quiz part of the course page, and the list of all course quizzes. Every button on the course page saves the form first, so nothing typed is lost when the step after it fails.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class CourseQuizController : Controller
{
    private readonly IMediator _mediator;

    public CourseQuizController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
        => View(await _mediator.Send(new GetPublishedCourseQuizzesQuery()));

    [HttpPost]
    public async Task<IActionResult> Remove(int[] quizIds)
    {
        var removed = await _mediator.Send(new RemoveCourseQuizzesCommand { QuizIds = quizIds });
        if (removed == 0)
            TempData["Error"] = "حدد اختبارًا واحدًا على الأقل.";
        else
            TempData["Success"] = $"أُزيلت الاختبارات المحددة، وعددها {ArabicNumerals.Format(removed)}. نتائج الطلاب وشهاداتهم باقية.";

        return RedirectToAction(nameof(Index));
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
        if (!await _mediator.Send(new SaveCourseQuizDraftCommand { Form = form }))
            return NotFound();

        var result = await nextStep();
        TempData[result.StatusCode == 200 ? "QuizSuccess" : "QuizError"] = result.Message;
        return RedirectToAction(nameof(CourseController.Edit), "Course", new { id = form.CourseId }, "quiz");
    }
}
