using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Apis.Dtos
{
    public class RatingDto
    {
        [Required]
        [Range(1, 5)]
        [Display(Name = "التقييم")]
        public int Value { get; set; }

        [Required]
        [Display(Name = "الدورة")]
        public int CourseId { get; set; }
    }
}
