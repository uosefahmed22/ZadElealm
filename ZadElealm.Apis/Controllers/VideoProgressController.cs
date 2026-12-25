using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZadElealm.Apis.Commands.VideoProgressCommands;
using ZadElealm.Apis.Dtos;
using ZadElealm.Apis.Dtos.Auth;
using ZadElealm.Apis.Dtos.DtosCourse;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.VideoProgressQueries;
using ZadElealm.Apis.Security;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class VideoProgressController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public VideoProgressController(IMediator mediator,CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }
        [HttpPost("update")]
        public async Task<ActionResult<VideoProgressDto>> UpdateProgress([FromBody] UpdateProgressRequest request)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null) {
                return BadRequest(new ApiResponse(400, "User not found"));
            }

            var command = new UpdateVideoProgressCommand
            {
                UserId = user.Id,
                VideoId = request.VideoId,
                WatchedDuration = TimeSpan.FromSeconds(request.WatchedSeconds)
            };

            var result = await _mediator.Send(command);
            return Respond(result);
        }

        [HttpGet("course/{courseId}")]
        public async Task<ActionResult<CourseProgressDto>> GetCourseProgress(int courseId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
            {
                return BadRequest(new ApiResponse(400, "User not found"));
            }

            var query = new GetCourseProgressQuery
            {
                UserId = user.Id,
                CourseId = courseId
            };

            var result = await _mediator.Send(query, cancellationToken);
            return result.StatusCode == StatusCodes.Status200OK
                ? Ok(result.Data)
                : Respond(result);
        }

        [HttpGet("check-eligibility/{courseId}")]
        public async Task<ActionResult<EligibilityResponse>> CheckQuizEligibility(int courseId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
            {
                return BadRequest(new ApiResponse(400, "User not found"));
            }

            var query = new CheckQuizEligibilityQuery
            {
                UserId = user.Id,
                CourseId = courseId
            };

            var result = await _mediator.Send(query, cancellationToken);
            return result.StatusCode == StatusCodes.Status200OK
                ? Ok(result.Data)
                : Respond(result);
        }

        [HttpGet("video/{videoId}")]
        public async Task<ActionResult<VideoProgressDto>> GetVideoProgress(int videoId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
            {
                return BadRequest(new ApiResponse(400, "User not found"));
            }

            var query = new GetVideoProgressQuery
            {
                UserId = user.Id,
                VideoId = videoId
            };

            var result = await _mediator.Send(query, cancellationToken);

            return result.StatusCode == StatusCodes.Status200OK
                ? Ok(result.Data)
                : Respond(result);
        }
    }
}
