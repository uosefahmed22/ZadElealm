using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Apis.Commands.RatingCommands;
using ZadElealm.Apis.Dtos;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Security;
using ZadElealm.Apis.Quaries.Review;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class RatingController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public RatingController(IMediator mediator, CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse>> AddRating([FromBody] RatingDto request)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new AddRatingCommand(request.Value, request.CourseId, user.Id);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpGet("can-rate/{courseId}")]
        public async Task<ActionResult<ApiResponse>> CanRate(int courseId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var canRate = await _mediator.Send(new GetUserAddRateingBeforeQuery(courseId, user.Id), cancellationToken);
            return Ok(new ApiDataResponse(200, canRate));
        }
    }
}
