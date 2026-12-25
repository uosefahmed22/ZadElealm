using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos.Auth
{
    public class UpdateProgressRequest
    {
        [Required]
        [Display(Name = "الفيديو")]
        public int VideoId { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        [Display(Name = "مدة المشاهدة")]
        public int WatchedSeconds { get; set; }
    }
}
