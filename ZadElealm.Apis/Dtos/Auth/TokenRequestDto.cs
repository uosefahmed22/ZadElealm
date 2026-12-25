using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos.Auth
{
    public class TokenRequestDto
    {
        [Required]
        [Display(Name = "رمز الدخول")]
        public string Token { get; set; }
        [Required]
        [Display(Name = "رمز التحديث")]
        public string RefreshToken { get; set; }
    }
}
