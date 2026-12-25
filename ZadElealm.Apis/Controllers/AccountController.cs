using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ZadElealm.Apis.Commands.AuthCommands;
using ZadElealm.Apis.Dtos.Auth;
using ZadElealm.Core.Errors;
using ZadElealm.Apis.Quaries.Auth;
using ZadElealm.Apis.Security;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Controllers
{
    public class AccountController : ApiBaseController
    {
        private readonly IMediator _mediator;
        private readonly CurrentUserProvider _currentUser;

        public AccountController(IMediator mediator, CurrentUserProvider currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }
        [HttpPost("login")]
        public async Task<ActionResult<UserDTO>> Login(LoginDTO loginDTO)
        {
            var command = new LoginCommand(loginDTO);
            var result = await _mediator.Send(command);

            return Respond(result);
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApiResponse>> Register(RegisterDTO registerDTO)
        {
            var command = new RegisterCommand(registerDTO);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpGet("current-user")]
        public async Task<ActionResult<ApiResponse>> GetCurrentUser()
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetCurrentUserQuery(
                user.Id,
                await HttpContext.GetTokenAsync(JwtBearerDefaults.AuthenticationScheme, "access_token"));
            var response = await _mediator.Send(query);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpPost("change-password")]
        public async Task<ActionResult<ApiResponse>> ChangePassword(ChangePasswordDTO changePasswordDTO)
        {
            if (string.IsNullOrEmpty(CurrentUserEmail))
                return UserNotFound();

            var command = new ChangePasswordCommand(
                CurrentUserId,
                User.FindFirstValue(JwtRegisteredClaimNames.Jti),
                changePasswordDTO);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpPost("update-profile-image")]
        public async Task<ActionResult<ApiResponse>> UpdateProfileImage(IFormFile? file)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new UpdateProfileImageCommand(user.Id, file);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
        [HttpGet("get-User-Profile")]
        public async Task<ActionResult<ApiResponse>> GetProfile()
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var query = new GetUserProfileQuery(user.Id);
            var response = await _mediator.Send(query);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
        [HttpPost("send-email-otp")]
        public async Task<ActionResult<ApiResponse>> SendEmailOtp([FromBody] SendChangeEmailOtpDto sendChangeEmailOtpDto)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new SendChangeEmailOtpCommand(user.Email!, sendChangeEmailOtpDto.Password, sendChangeEmailOtpDto.NewEmail);
            var response = await _mediator.Send(command);
           
            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
        [HttpPost("update-email")]
        public async Task<ActionResult<ApiResponse>> UpdateEmail([FromBody] UpdateEmailDto request)
        {
            var user = await _currentUser.FindAsync(User);
            if (user == null)
                return UserNotFound();

            var command = new UpdateEmailCommand(user.Id, request.NewEmail, request.Token);
            var response = await _mediator.Send(command);

            return Respond(response);
        }
       
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "User")]
        [HttpPost("update-profile")]
        public async Task<ActionResult<ApiResponse>> UpdateProfile([FromBody] UpdateProfileDto request)
        {
            if (string.IsNullOrEmpty(CurrentUserEmail))
                return UserNotFound();

            var command = new UpdateProfileCommand(request.DisplayName, request.PhoneNumber, CurrentUserId);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("forget-password")]
        public async Task<ActionResult<ApiResponse>> ForgetPassword([Display(Name = "البريد الإلكتروني")] string email)
        {
            var command = new ForgetPasswordCommand(email);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpDelete("delete-account")]
        public async Task<ActionResult<ApiResponse>> DeleteAccount([FromBody] DeleteAccountDto request)
        {
            if (string.IsNullOrEmpty(CurrentUserEmail))
                return UserNotFound();

            var command = new DeleteAccountCommand(CurrentUserId, request.Password);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("verify-otp")]
        public async Task<ActionResult<ApiResponse>> VerifyOtp(
            [Display(Name = "البريد الإلكتروني")] string email,
            [Display(Name = "رمز التحقق")] string otp)
        {
            var command = new VerifyOtpCommand(email, otp);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("reset-password")]
        public async Task<ActionResult<ApiResponse>> ResetPassword(ResetPasswordDTO resetPasswordDTO)
        {
            var command = new ResetPasswordCommand(resetPasswordDTO);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("resend-confirmation-email")]
        public async Task<ActionResult<ApiResponse>> ResendConfirmationEmail(
            [EmailAddress, Display(Name = "البريد الإلكتروني")] string email)
        {
            var command = new ResendConfirmationEmailCommand(email);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("refresh-token")]
        public async Task<ActionResult<ApiResponse>> RefreshToken([FromBody] TokenRequestDto tokenRequest)
        {
            var command = new RefreshTokenCommand(tokenRequest);
            var response = await _mediator.Send(command);

            return Respond(response);
        }

        [HttpPost("revoke-token")]
        public async Task<ActionResult<ApiResponse>> RevokeToken([FromBody] TokenRequestDto tokenRequest)
        {
            var command = new RevokeTokenCommand(tokenRequest);
            var response = await _mediator.Send(command);

            return Respond(response);
        }
       
        [HttpGet("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            var command = new ConfirmEmailCommand(userId, token);
            var response = await _mediator.Send(command);

            if (response.StatusCode == 200 && response.Message != null)
                return Redirect(response.Message);

            return Respond(response);
        }
    }
}
