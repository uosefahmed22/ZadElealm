using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Apis.Commands.ReviewCommands;
using ZadElealm.Apis.Dtos;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Review;
using ZadElealm.Apis.Security;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class ReviewController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public ReviewController(IMediator mediator, CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse>> AddReview([FromBody] ReviewDto request)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new AddReviewCommand(request.ReviewText, request.CourseId, user.Id);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("{reviewId}/like")]
        public async Task<ActionResult<ApiResponse>> ToggleLike(int reviewId) 
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new ToggleLikeCommand
            {
                ReviewId = reviewId,
                UserId = user.Id
            };

            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpDelete("{reviewId}")]
        public async Task<ActionResult<ApiResponse>> DeleteReview(int reviewId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new DeleteReviewCommand(reviewId, user.Id);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpGet("user-add-rateing-before/{courseId}")]
        public async Task<ActionResult<ApiResponse>> GetUserAddRateingBefore(int courseId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetUserAddRateingBeforeQuery(courseId, user.Id);
            var response = await _mediator.Send(query, cancellationToken);
            return Ok(response);
        }
    }
}