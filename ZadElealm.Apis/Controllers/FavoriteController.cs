using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Apis.Commands.FavoriteCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Favorite;
using ZadElealm.Apis.Security;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class FavoriteController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public FavoriteController(IMediator mediator,CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse>> GetFavorites(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(CurrentUserEmail))
                return Unauthorized(new ApiResponse(401, "المستخدم غير موجود"));

            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetFavoriteCoursesQuery(user.Id);
            var response = await _mediator.Send(query, cancellationToken);

            return Respond(response);
        }

        [HttpPost("{courseId}")]
        public async Task<ActionResult<ApiResponse>> AddToFavorites(int courseId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new AddFavoriteCourseCommand(user.Id, courseId);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpDelete("{courseId}")]
        public async Task<ActionResult<ApiResponse>> RemoveFromFavorites(int courseId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new RemoveFavoriteCourseCommand(user.Id, courseId);
            var response = await _mediator.Send(command);

            return Respond(response);
        }
    }
}
