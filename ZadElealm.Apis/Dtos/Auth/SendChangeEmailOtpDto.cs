using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos.Auth
{
    public class SendChangeEmailOtpDto
    {
        [Required]
        [EmailAddress]
        [Display(Name = "البريد الإلكتروني الجديد")]
        public string NewEmail { get; set; } = string.Empty;
        [Required]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; } = string.Empty;
    }
}
