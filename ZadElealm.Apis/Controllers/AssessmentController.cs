using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Service;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Apis.Controllers;

[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
public sealed class AssessmentController : ApiBaseController
{
    private readonly IAssessmentService _assessmentService;
    private readonly CurrentUserProvider _currentUser;

    public AssessmentController(
        IAssessmentService assessmentService,
        CurrentUserProvider currentUser)
    {
        _assessmentService = assessmentService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse>> GetAvailable()
    {
        var user = await _currentUser.FindAsync(User);
        if (user == null)
            return UserNotFound();

        var response = await _assessmentService.GetAvailableAssessmentsAsync(user.Id);
        return Respond(response);
    }

    [HttpGet("{assessmentId:int}")]
    public async Task<ActionResult<ApiResponse>> GetAssessment(int assessmentId)
    {
        var user = await _currentUser.FindAsync(User);
        if (user == null)
            return UserNotFound();

        var response = await _assessmentService.GetAssessmentAsync(user.Id, assessmentId);
        return Respond(response);
    }

    [HttpPost("{assessmentId:int}/submit")]
    public async Task<ActionResult<ApiResponse>> Submit(
        int assessmentId,
        [FromBody] AssessmentSubmissionDto submission)
    {
        var user = await _currentUser.FindAsync(User);
        if (user == null)
            return UserNotFound();

        var response = await _assessmentService
            .SubmitAssessmentAsync(user.Id, assessmentId, submission);
        return Respond(response);
    }
}
