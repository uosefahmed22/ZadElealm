using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZadElealm.Apis.Commands.ReplyCommand;
using ZadElealm.Apis.Commands.Review;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Review;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Repositories;
using ZadElealm.Apis.Dtos;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class ReplyController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;
        public ReplyController(IMediator mediator, 
            CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpPost("likeReply/{replyId}")]
        [HttpPost("{replyId}/like")]
        public async Task<IActionResult> LikeReply(int replyId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new LikeReplyCommand(replyId, user.Id);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpDelete("{replyId}/reply")]
        [HttpDelete("{replyId}")]
        public async Task<ActionResult<ApiResponse>> DeleteReply(int replyId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new DeleteReplyreviewCommand(replyId, user.Id);
            var response = await _mediator.Send(command);
            return Respond(response);
        }

        [HttpGet("{reviewId}/replies")]
        [HttpGet("review/{reviewId}")]
        public async Task<ActionResult<ApiResponse>> GetReplies(int reviewId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetReviewRepliesQuery(reviewId, user.Id);
            var response = await _mediator.Send(query, cancellationToken);

            return Respond(response);
        }

        [HttpPost("addReply/{reviewId}")]
        [HttpPost("review/{reviewId}")]
        public async Task<ActionResult<ApiResponse>> AddReply(int reviewId, [FromBody] ReplyRequestDto request)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new AddReplyCommand
            {
                ReviewId = reviewId,
                ReplyText = request.ReplyText,
                UserId = user.Id
            };
            var response = await _mediator.Send(command);

            return Respond(response);
        }
    }
}
