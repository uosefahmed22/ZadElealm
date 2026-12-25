using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos.Auth
{
    public class ResetPasswordDTO
    {
        [EmailAddress]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; }
        /// <summary>The token returned when the code was verified.</summary>
        public string? ResetToken { get; set; }

        [Display(Name = "كلمة المرور الجديدة")]
        public string NewPassword { get; set; }
        [Compare("NewPassword", ErrorMessage = "كلمتا المرور غير متطابقتين")]
        [Display(Name = "تأكيد كلمة المرور")]
        public string ConfirmPassword { get; set; }
    }
}
