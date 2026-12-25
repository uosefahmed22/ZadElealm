using AdminDashboard.Commands.RoleCommand;
using AdminDashboard.Options;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Handlers.RoleHandler
{
    public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, ApiResponse>
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly string _primaryAdminEmail;
        private readonly int _maxAdminCount;

        public CreateRoleCommandHandler(
            RoleManager<IdentityRole> roleManager,
            UserManager<AppUser> userManager,
            IOptionsSnapshot<AdminSettings> adminSettings)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _primaryAdminEmail = adminSettings.Value.PrimaryAdminEmail;
            _maxAdminCount = adminSettings.Value.MaxAdminCount;
        }
        public async Task<ApiResponse> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
        {
            var confirmedAdmin = await _userManager.FindByEmailAsync(_primaryAdminEmail);
            if (confirmedAdmin != null && !confirmedAdmin.EmailConfirmed)
            {
                return new ApiResponse(400, "المستخدم الرئيسي لم يتم تأكيد بريده الإلكتروني بعد.");
            }

            var rolesCount = await _roleManager.Roles.CountAsync();
            if (rolesCount >= _maxAdminCount)
            {
                return new ApiResponse(400, $"لا يمكن إضافة المزيد من الأدوار. الحد الأقصى هو {ZadElealm.Core.Localization.ArabicNumerals.Format(_maxAdminCount)} أدوار.");
            }

            var roleExists = await _roleManager.RoleExistsAsync(request.Name);
            if (roleExists)
            {
                return new ApiResponse(400, "الدور موجود بالفعل!");
            }

            var result = await _roleManager.CreateAsync(new IdentityRole(request.Name));
            return result.Succeeded
                ? new ApiResponse(200, "تم إنشاء الدور بنجاح.")
                : new ApiResponse(400, "حدث خطأ أثناء إنشاء الدور.");
        }
    }
}
