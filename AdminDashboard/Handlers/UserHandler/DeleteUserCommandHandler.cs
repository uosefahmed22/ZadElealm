using AdminDashboard.Commands.UserCommand;
using AdminDashboard.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace AdminDashboard.Handlers.UserHandler
{
    public class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, ApiResponse>
    {
        private readonly UserManager<AppUser> _userManager;

        public DeleteUserCommandHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<ApiResponse> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdIncludingInactiveAsync(request.UserId, cancellationToken);
            if (user == null)
                return new ApiResponse(404, "المستخدم غير موجود.");

            if (user.IsDeleted)
                return new ApiResponse(400, "هذا الحساب محذوف بالفعل.");

            if (await _userManager.IsInRoleAsync(user, "Admin"))
                return new ApiResponse(400, "لا يمكن حذف حساب مسؤول.");

            // The same as a student closing the account: the certificates and progress stay, and the primary
            // admin can switch the account back on.
            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;
            var result = await _userManager.UpdateAsync(user);

            return result.Succeeded
                ? new ApiResponse(200, "تم حذف المستخدم بنجاح.")
                : new ApiResponse(500, "حدث خطأ أثناء حذف المستخدم.");
        }
    }
}
