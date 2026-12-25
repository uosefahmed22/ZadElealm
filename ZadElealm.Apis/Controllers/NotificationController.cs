using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZadElealm.Apis.Commands.Notification;
using ZadElealm.Apis.Dtos;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Notification;
using ZadElealm.Core.Models;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Repositories;
using ZadElealm.Repository.Repositories;

namespace ZadElealm.Apis.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
    public class NotificationController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public NotificationController(IMediator mediator, CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse>> GetNotifications(CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetUserNotificationsQuery(user.Id);
            var response = await _mediator.Send(query, cancellationToken);

            return Respond(response);
        }
       
        [HttpPost("mark-all-as-read")]
        public async Task<ActionResult<ApiResponse>> MarkAllAsRead()
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new MarkAllNotificationsAsReadCommand(user.Id);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("mark-as-read/{notificationId}")]
        public async Task<ActionResult<ApiResponse>> MarkAsRead(int notificationId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new MarkNotificationAsReadCommand(user.Id, notificationId);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpDelete("{notificationId}")]
        public async Task<ActionResult<ApiResponse>> DeleteNotification(int notificationId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new DeleteNotificationCommand(user.Id, notificationId);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpGet("{notificationId}")]
        public async Task<ActionResult<ApiResponse>> GetNotificationById(int notificationId)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetNotificationByIdQuery(user.Id, notificationId);
            var response = await _mediator.Send(query);

            return Respond(response);
        }
    }
}
