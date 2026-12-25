using AdminDashboard.Commands.AdminCommand;
using AdminDashboard.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Handlers.AdminHandler
{
    public class AddAdminCommandHandler : IRequestHandler<AddAdminCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly AdminLimit _adminLimit;

        public AddAdminCommandHandler(UserManager<AppUser> userManager, AdminLimit adminLimit)
        {
            _userManager = userManager;
            _adminLimit = adminLimit;
        }

        public async Task<ApiResponse> Handle(AddAdminCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.RequestedByEmail) ||
                await _userManager.FindByEmailAsync(request.RequestedByEmail) == null)
            {
                return new ApiResponse(401, "المستخدم غير موجود");
            }

            if (await _adminLimit.IsReachedAsync())
                return new ApiResponse(400, _adminLimit.Message);

            // Closed accounts still hold their email in the database, so saving a second one would fail.
            var normalizedEmail = _userManager.NormalizeEmail(request.Email);
            var emailIsTaken = await _userManager.Users
                .IgnoreQueryFilters()
                .AnyAsync(user => user.NormalizedEmail == normalizedEmail || user.NormalizedUserName == normalizedEmail, cancellationToken);
            if (emailIsTaken)
                return new ApiResponse(400, "البريد الإلكتروني مستخدم في حساب موجود أو محذوف.");

            var user = new AppUser
            {
                DisplayName = request.DisplayName,
                UserName = request.Email,
                Email = request.Email,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                return new ApiResponse(400, result.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
                    ? "كلمة المرور ضعيفة: ٨ أحرف على الأقل، وفيها حرف إنجليزي صغير."
                    : "تعذر إنشاء حساب المسؤول. تأكد من البيانات وحاول مرة أخرى.");
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Admin");
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return new ApiResponse(400, "تعذر منح الحساب صلاحية المسؤول، فلم يُنشأ الحساب.");
            }

            return new ApiResponse(200, "تمت إضافة المسؤول بنجاح.");
        }
    }
}
