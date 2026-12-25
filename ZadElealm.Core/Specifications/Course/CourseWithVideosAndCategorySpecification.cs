namespace ZadElealm.Core.Specifications.Course;

public sealed class CourseWithVideosAndCategorySpecification : BaseSpecification<Core.Models.Course>
{
    public CourseWithVideosAndCategorySpecification(int courseId) : base(course => course.Id == courseId)
    {
        Includes.Add(course => course.Videos);
        Includes.Add(course => course.Category);
    }
}
