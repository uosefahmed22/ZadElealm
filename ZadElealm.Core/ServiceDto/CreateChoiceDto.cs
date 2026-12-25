using System.ComponentModel.DataAnnotations;

namespace ZadElealm.Core.ServiceDto
{
    public class CreateChoiceDto
    {
        [Required]
        [StringLength(200)]
        public string Text { get; set; }
    }
}
