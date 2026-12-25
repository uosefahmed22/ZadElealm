namespace ZadElealm.Core.ServiceDto
{
    public class QuestionResultDto
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public bool IsCorrect { get; set; }
        public int SelectedChoice { get; set; }
        /// <summary>Null until the student passes, so a failed attempt never hands over the answers.</summary>
        public int? CorrectChoice { get; set; }
    }
}
