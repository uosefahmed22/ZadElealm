namespace ZadElealm.Core.Models
{
    public class Category : BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string ImageUrl { get; set; }
        public List<Course> Courses { get; set; }
        public ICollection<Assessment> Assessments { get; set; } = new List<Assessment>();
    }
}
