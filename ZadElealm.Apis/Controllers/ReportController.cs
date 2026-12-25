using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZadElealm.Apis.Commands.Report;
using ZadElealm.Apis.Dtos;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Security;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class ReportController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public ReportController(IMediator mediator, CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse>> AddReport([FromBody] CreateReportDto reportDto)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return Unauthorized(new ApiResponse(401, "المستخدم غير مصرح"));

            var command = new AddReportCommand(user.Id, reportDto);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

    }
}
