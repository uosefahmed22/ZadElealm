using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Apis.Commands.EnrollmentCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.EnrollmentQuery;
using ZadElealm.Apis.Security;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class EnrollmentController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public EnrollmentController(
            IMediator mediator,
            CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpPost("{courseId}")]
        public async Task<ActionResult<ApiResponse>> EnrollCourse(int courseId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null) 
                return UserNotFound();

            var command = new EnrollCourseCommand(courseId, user.Id);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpDelete("{courseId}")]
        public async Task<ActionResult<ApiResponse>> UnenrollCourse(int courseId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new UnenrollCourseCommand(courseId, user.Id);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse>> GetEnrolledCourses(CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);

            if (user == null)
                return UserNotFound();

            var query = new GetEnrolledCoursesQuery(user.Id);
            var response = await _mediator.Send(query, cancellationToken);

            return Respond(response);
        }
    }
}
