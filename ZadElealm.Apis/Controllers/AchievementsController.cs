using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Apis.Commands.AchievementCommands;
using ZadElealm.Apis.Quaries.AchievementQueries;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Controllers;

[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
public sealed class AchievementsController : ApiBaseController
{
    private readonly IMediator _mediator;
    private readonly CurrentUserProvider _currentUser;

    public AchievementsController(IMediator mediator, CurrentUserProvider currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet("mine")]
    [ProducesResponseType(typeof(ApiDataResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiDataResponse>> GetMine(CancellationToken cancellationToken)
    {
        var user = await _currentUser.FindAsync(User);
        if (user == null)
            return UserNotFound();

        var query = new GetMyAchievementsQuery(user.Id);
        var response = await _mediator.Send(query, cancellationToken);

        return Respond(response);
    }

    [HttpPost("check-in")]
    [ProducesResponseType(typeof(ApiDataResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiDataResponse>> CheckIn(CancellationToken cancellationToken)
    {
        var user = await _currentUser.FindAsync(User);
        if (user == null)
            return UserNotFound();

        var command = new CheckInCommand(user.Id);
        var response = await _mediator.Send(command, cancellationToken);

        return Respond(response);
    }
}
