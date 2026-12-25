using AdminDashboard.Commands.AdminCommand;
using AdminDashboard.Dto;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Handlers.AdminHandler
{
    public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public LoginCommandHandler(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                return new LoginResult { Succeeded = false, ErrorMessage = "البريد الإلكتروني أو كلمة المرور غير صحيحة." };
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                return new LoginResult { Succeeded = false, ErrorMessage = "البريد الإلكتروني أو كلمة المرور غير صحيحة." };
            }

            if (!await _userManager.IsInRoleAsync(user, "Admin"))
            {
                return new LoginResult { Succeeded = false, ErrorMessage = "البريد الإلكتروني أو كلمة المرور غير صحيحة." };
            }

            return new LoginResult { Succeeded = true, User = user };
        }
    }
}
