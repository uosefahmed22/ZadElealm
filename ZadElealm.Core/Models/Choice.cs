namespace ZadElealm.Core.Models
{
    public class Choice : BaseEntity
    {
        public string Text { get; set; }
        public int QuestionId { get; set; }
        public Question Question { get; set; }
    }
}
