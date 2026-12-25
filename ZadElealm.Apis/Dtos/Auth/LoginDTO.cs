using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos.Auth
{
    public class LoginDTO
    {
        [Required]
        [EmailAddress]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; }
        [Required]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; }
    }
}
