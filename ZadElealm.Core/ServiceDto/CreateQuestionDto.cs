using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Core.ServiceDto
{
    public class CreateQuestionDto
    {
        [Required]
        [StringLength(500)]
        public string Text { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int CorrectChoiceIndex { get; set; }

        [Required]
        [MinLength(2, ErrorMessage = "يجب أن يحتوي السؤال على خيارين على الأقل")]
        public List<CreateChoiceDto> Choices { get; set; }
    }
}
