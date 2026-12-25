using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Apis.Commands.AssessmentCommands;
using ZadElealm.Apis.Quaries.AssessmentQueries;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Errors;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Apis.Controllers;

[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
public sealed class AssessmentController : ApiBaseController
{
    private readonly IMediator _mediator;
    private readonly CurrentUserProvider _currentUser;

    public AssessmentController(IMediator mediator, CurrentUserProvider currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse>> GetAvailable(CancellationToken cancellationToken)
    {
        var user = await _currentUser.FindAsync(User);
        if (user == null)
            return UserNotFound();

        var query = new GetAvailableAssessmentsQuery(user.Id);
        var response = await _mediator.Send(query, cancellationToken);

        return Respond(response);
    }

    [HttpGet("{assessmentId:int}")]
    public async Task<ActionResult<ApiResponse>> GetAssessment(int assessmentId)
    {
        var user = await _currentUser.FindAsync(User);
        if (user == null)
            return UserNotFound();

        var command = new StartAssessmentCommand(user.Id, assessmentId);
        var response = await _mediator.Send(command);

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

        var command = new SubmitAssessmentCommand(user.Id, assessmentId, submission);
        var response = await _mediator.Send(command);

        return Respond(response);
    }
}
