namespace ZadElealm.Core.Models
{
    public class Question : BaseEntity
    {
        public string Text { get; set; }
        public string? ImageUrl { get; set; }
        public int CorrectChoiceId { get; set; }
        public List<Choice> Choices { get; set; }
        public int QuizId { get; set; }
        public Quiz Quiz { get; set; }
    }
}
