using Microsoft.EntityFrameworkCore;

namespace ZadElealm.Core.Specifications.Quiz;

/// <summary>The quiz students of a course see, with its questions and choices.</summary>
public sealed class PublishedCourseQuizSpecification : BaseSpecification<Core.Models.Quiz>
{
    public PublishedCourseQuizSpecification(int courseId) : base(quiz => quiz.CourseId == courseId)
    {
        AddThenInclude(query => query
            .Include(quiz => quiz.Questions.OrderBy(question => question.Id))
            .ThenInclude(question => question.Choices.OrderBy(choice => choice.Id)));

        // The course page lists quizzes oldest first and opens the first one.
        AddOrderBy(quiz => quiz.CreatedAt);
        ApplySplitQuery();
    }
}
