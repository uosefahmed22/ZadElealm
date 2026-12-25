using Microsoft.AspNetCore.Identity;
using ZadElealm.Apis.Dtos.Auth;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;

namespace ZadElealm.Apis.Accounts;

/// <summary>
/// Creates a student account together with its role; a half-created account is never left behind.
/// </summary>
public sealed class StudentAccountCreator
{
    private const string StudentRole = "User";
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public StudentAccountCreator(
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<(AppUser? User, ApiResponse? Error)> CreateAsync(RegisterDTO registration)
    {
        if (!await EnsureStudentRoleAsync())
            return (null, new ApiResponse(500, "فشل في إنشاء الدور"));

        var user = new AppUser
        {
            DisplayName = registration.DisplayName,
            Email = registration.Email,
            // The whole email: "ahmed" alone would let only one ahmed register across all providers.
            UserName = registration.Email
        };

        var createResult = await _userManager.CreateAsync(user, registration.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(", ", createResult.Errors.Select(error => error.Description));
            return (null, new ApiResponse(400, $"فشل في إنشاء الحساب: {errors}"));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, StudentRole);
        if (!roleResult.Succeeded)
        {
            await RemoveAsync(user);
            return (null, new ApiResponse(400, "فشل في إضافة المستخدم إلى الدور"));
        }

        return (user, null);
    }

    public Task RemoveAsync(AppUser user) => _userManager.DeleteAsync(user);

    private async Task<bool> EnsureStudentRoleAsync()
    {
        if (await _roleManager.FindByNameAsync(StudentRole) != null)
            return true;

        var result = await _roleManager.CreateAsync(new IdentityRole(StudentRole));
        return result.Succeeded;
    }
}
