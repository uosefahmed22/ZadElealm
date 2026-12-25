using AdminDashboard.Commands.UserCommand;
using AdminDashboard.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Handlers.UserHandler
{
    public class UpdateUserRolesCommandHandler : IRequestHandler<UpdateUserRolesCommand, ApiResponse>
    {
        private const string AdminRole = "Admin";

        private readonly UserManager<AppUser> _userManager;
        private readonly PrimaryAdminPolicy _primaryAdmin;
        private readonly AdminLimit _adminLimit;

        public UpdateUserRolesCommandHandler(
            UserManager<AppUser> userManager,
            PrimaryAdminPolicy primaryAdmin,
            AdminLimit adminLimit)
        {
            _userManager = userManager;
            _primaryAdmin = primaryAdmin;
            _adminLimit = adminLimit;
        }

        public async Task<ApiResponse> Handle(UpdateUserRolesCommand request, CancellationToken cancellationToken)
        {
            var form = request.Model;
            var user = await _userManager.FindByIdIncludingInactiveAsync(form.UserId, cancellationToken);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود.");

            var currentRoles = await _userManager.GetRolesAsync(user);
            var rolesToRemove = form.Roles.Where(role => !role.IsSelected && currentRoles.Contains(role.Name)).ToList();
            var rolesToAdd = form.Roles.Where(role => role.IsSelected && !currentRoles.Contains(role.Name)).ToList();

            // Checked before anything is saved. Nobody else can give the primary admin the access back.
            if (_primaryAdmin.IsPrimaryAdmin(user) &&
                (form.IsDeleted || !form.IsConfirmed || rolesToRemove.Any(role => role.Name == AdminRole)))
            {
                return new ApiResponse(400, "لا يمكن إيقاف حساب المسؤول الرئيسي أو سحب صلاحيته.");
            }

            if (rolesToAdd.Any(role => role.Name == AdminRole) && await _adminLimit.IsReachedAsync())
                return new ApiResponse(400, _adminLimit.Message);

            user.DisplayName = form.UserName;
            user.DeletedAt = form.IsDeleted ? user.DeletedAt ?? DateTime.UtcNow : null;
            user.IsDeleted = form.IsDeleted;
            user.EmailConfirmed = form.IsConfirmed;
            if (!(await _userManager.UpdateAsync(user)).Succeeded)
                return new ApiResponse(400, "تعذر حفظ بيانات المستخدم.");

            foreach (var role in rolesToRemove)
            {
                if (!(await _userManager.RemoveFromRoleAsync(user, role.Name)).Succeeded)
                    return new ApiResponse(400, "تعذر تعديل أدوار المستخدم.");
            }

            foreach (var role in rolesToAdd)
            {
                if (!(await _userManager.AddToRoleAsync(user, role.Name)).Succeeded)
                    return new ApiResponse(400, "تعذر تعديل أدوار المستخدم.");
            }

            return new ApiResponse(200, "تم حفظ بيانات المستخدم.");
        }
    }
}
