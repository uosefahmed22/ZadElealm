using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Localization;

namespace ZadElealm.Apis.Localization;

/// <summary>The account rules' refusals, which registration and password screens show as they are.</summary>
public sealed class ArabicIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError()
        => Error(nameof(DefaultError), "حدث خطأ غير متوقع");

    public override IdentityError ConcurrencyFailure()
        => Error(nameof(ConcurrencyFailure), "تغيرت بيانات الحساب أثناء الحفظ. حاول مرة أخرى");

    public override IdentityError PasswordMismatch()
        => Error(nameof(PasswordMismatch), "كلمة المرور غير صحيحة");

    public override IdentityError InvalidToken()
        => Error(nameof(InvalidToken), "الرمز غير صالح أو منتهي الصلاحية");

    public override IdentityError RecoveryCodeRedemptionFailed()
        => Error(nameof(RecoveryCodeRedemptionFailed), "رمز الاسترداد غير صحيح");

    public override IdentityError LoginAlreadyAssociated()
        => Error(nameof(LoginAlreadyAssociated), "وسيلة الدخول مرتبطة بحساب آخر");

    public override IdentityError InvalidUserName(string? userName)
        => Error(nameof(InvalidUserName), "اسم المستخدم يحتوي على رموز غير مسموح بها");

    public override IdentityError InvalidEmail(string? email)
        => Error(nameof(InvalidEmail), "البريد الإلكتروني غير صالح");

    public override IdentityError DuplicateUserName(string userName)
        => Error(nameof(DuplicateUserName), "اسم المستخدم مستخدم بالفعل");

    public override IdentityError DuplicateEmail(string email)
        => Error(nameof(DuplicateEmail), "البريد الإلكتروني مستخدم بالفعل");

    public override IdentityError InvalidRoleName(string? role)
        => Error(nameof(InvalidRoleName), "اسم الدور غير صالح");

    public override IdentityError DuplicateRoleName(string role)
        => Error(nameof(DuplicateRoleName), "اسم الدور مستخدم بالفعل");

    public override IdentityError UserAlreadyHasPassword()
        => Error(nameof(UserAlreadyHasPassword), "للحساب كلمة مرور بالفعل");

    public override IdentityError UserLockoutNotEnabled()
        => Error(nameof(UserLockoutNotEnabled), "لا يمكن إيقاف هذا الحساب مؤقتًا");

    public override IdentityError UserAlreadyInRole(string role)
        => Error(nameof(UserAlreadyInRole), "المستخدم لديه هذا الدور بالفعل");

    public override IdentityError UserNotInRole(string role)
        => Error(nameof(UserNotInRole), "المستخدم ليس لديه هذا الدور");

    public override IdentityError PasswordTooShort(int length)
        => Error(nameof(PasswordTooShort), $"يجب ألا تقل كلمة المرور عن {ArabicNumerals.Format(length)} أحرف");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
        => Error(
            nameof(PasswordRequiresUniqueChars),
            $"يجب أن تحتوي كلمة المرور على {ArabicNumerals.Format(uniqueChars)} رموز مختلفة على الأقل");

    public override IdentityError PasswordRequiresNonAlphanumeric()
        => Error(nameof(PasswordRequiresNonAlphanumeric), "يجب أن تحتوي كلمة المرور على رمز خاص");

    public override IdentityError PasswordRequiresDigit()
        => Error(nameof(PasswordRequiresDigit), "يجب أن تحتوي كلمة المرور على رقم");

    public override IdentityError PasswordRequiresLower()
        => Error(nameof(PasswordRequiresLower), "يجب أن تحتوي كلمة المرور على حرف إنجليزي صغير");

    public override IdentityError PasswordRequiresUpper()
        => Error(nameof(PasswordRequiresUpper), "يجب أن تحتوي كلمة المرور على حرف إنجليزي كبير");

    private static IdentityError Error(string code, string description)
        => new() { Code = code, Description = description };
}
