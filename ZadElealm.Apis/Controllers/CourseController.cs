using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Course;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class CourseController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public CourseController(IMediator mediator, CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }
        [HttpGet("{courseId}")]
        public async Task<IActionResult> GetCourseWithAllData(int courseId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetCourseWithAllDataQuery(courseId, user.Id);
            var result = await _mediator.Send(query, cancellationToken);

            return Respond(result);
        }
    } 
}
