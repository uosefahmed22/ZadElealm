using AdminDashboard.Commands.RoleCommand;
using MediatR;
using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Handlers.RoleHandler
{
    public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, ApiResponse>
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public UpdateRoleCommandHandler(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        public async Task<ApiResponse> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
        {
            var roleExists = await _roleManager.RoleExistsAsync(request.Name);
            if (roleExists)
                return new ApiResponse(400, "الدور موجود بالفعل!");

            var roleToUpdate = await _roleManager.FindByIdAsync(request.Id);
            if (roleToUpdate == null)
                return new ApiResponse(400, "الدور غير موجود!");

            // The pages check these names, so renaming "Admin" would lock every admin out.
            if (roleToUpdate.Name == "Admin" || roleToUpdate.Name == "User")
                return new ApiResponse(400, "لا يمكن تعديل هذا الدور!");

            roleToUpdate.Name = request.Name;
            var ApiResponse = await _roleManager.UpdateAsync(roleToUpdate);

            return ApiResponse.Succeeded
                ? new ApiResponse(200, "تم تحديث الدور بنجاح.")
                : new ApiResponse(400, "حدث خطأ أثناء تحديث الدور.");
        }
    }
}
