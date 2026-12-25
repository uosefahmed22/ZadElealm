using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos.Auth
{
    public class RegisterDTO
    {
        [Required]
        [RegularExpression(@"^[\u0600-\u06FF\s]+$",
            ErrorMessage = "يجب إدخال الاسم باللغة العربية فقط")]
        [StringLength(100, ErrorMessage = "الاسم يجب ألا يزيد على ١٠٠ حرف")]
        [Display(Name = "الاسم")]
        public string DisplayName { get; set; }
        [Required]
        [EmailAddress]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; }
        [Required]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; }

    }
}
