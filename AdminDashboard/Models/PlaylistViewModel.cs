using System.ComponentModel.DataAnnotations;

namespace AdminDashboard.Models
{
    public class PlaylistViewModel
    {
        [Required]
        public string PlaylistUrl { get; set; }

        [Required]
        public int CategoryId { get; set; }

        public string? CourseLanguage { get; set; }
        public string? Author { get; set; }

        /// <summary>Go on to the course's quiz once the course is saved.</summary>
        public bool AddQuiz { get; set; }

        [StringLength(CourseQuizRules.TopicLength, ErrorMessage = "الموضوع أطول من المسموح.")]
        public string? QuizTopic { get; set; }

        /// <summary>A topic says as much as the tick box, so one typed without it is not lost.</summary>
        public bool WantsQuiz => AddQuiz || !string.IsNullOrWhiteSpace(QuizTopic);
    }
}
