using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ZadElealm.Apis.Commands.QuizCommands;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.QuizQuery;
using ZadElealm.Core.Models;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Core.ServiceDto;
using ZadElealm.Core.Specifications;
using ZadElealm.Service.AppServices;

namespace ZadElealm.Apis.Controllers
{
    public class QuizController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public QuizController(IMediator mediator, CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
        [HttpGet("{quizId}")]
        public async Task<ActionResult<ApiResponse>> GetQuiz(int quizId, CancellationToken cancellationToken)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
            {
                return UserNotFound();
            }
            var query = new GetQuizQuery(quizId, user.Id);
            var response = await _mediator.Send(query, cancellationToken);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
        [HttpPost("submit")]
        public async Task<ActionResult<ApiResponse>> SubmitQuiz(QuizSubmissionDto submission)
        {
            var user = await _currentUser.FindAsync(User);

            if (user == null)
                return UserNotFound();

            var command = new SubmitQuizCommand(user.Id, submission);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
        [HttpPost("create")]
        public async Task<ActionResult<ApiResponse>> CreateQuiz([FromBody] CreateQuizDto quizDto)
        {
            var command = new CreateQuizCommand(quizDto);
            var response = await _mediator.Send(command);

            return Respond(response);
        }
    }
}