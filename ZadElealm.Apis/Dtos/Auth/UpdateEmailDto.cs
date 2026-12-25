using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos.Auth
{
    public class UpdateEmailDto
    {
        [Required]
        [EmailAddress]
        [Display(Name = "البريد الإلكتروني الجديد")]
        public string NewEmail { get; set; } = string.Empty;
        [Required]
        [Display(Name = "رمز التحقق")]
        public string Token { get; set; } = string.Empty;
    }
}
