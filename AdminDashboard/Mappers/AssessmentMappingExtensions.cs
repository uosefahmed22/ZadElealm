using AdminDashboard.Models;
using ZadElealm.Core.Models;

namespace AdminDashboard.Mappers;

public static class AssessmentMappingExtensions
{
    public static AssessmentDashboardItemViewModel ToListItem(this Assessment assessment) => new()
    {
        Id = assessment.Id,
        Name = assessment.Name,
        Description = assessment.Description,
        CategoryName = assessment.Category.Name,
        PassingScore = assessment.PassingScore,
        DurationMinutes = assessment.DurationMinutes,
        IsActive = assessment.IsActive,
        FormCount = assessment.Forms.Count,
        QuestionCount = assessment.Forms.Sum(form => form.Questions.Count)
    };

    public static AssessmentDashboardDetailsViewModel ToDetails(this Assessment assessment) => new()
    {
        Id = assessment.Id,
        Name = assessment.Name,
        Description = assessment.Description,
        CategoryName = assessment.Category.Name,
        PassingScore = assessment.PassingScore,
        DurationMinutes = assessment.DurationMinutes,
        IsActive = assessment.IsActive,
        Forms = assessment.Forms.OrderBy(form => form.InternalCode).Select(ToViewModel).ToList()
    };

    private static AssessmentFormAdminViewModel ToViewModel(AssessmentForm form) => new()
    {
        Id = form.Id,
        InternalCode = form.InternalCode,
        IsActive = form.IsActive,
        Questions = form.Questions.OrderBy(question => question.DisplayOrder).Select(ToViewModel).ToList()
    };

    private static AssessmentQuestionAdminViewModel ToViewModel(AssessmentQuestion question) => new()
    {
        Id = question.Id,
        Text = question.Text,
        DisplayOrder = question.DisplayOrder,
        Difficulty = ToArabicLabel(question.Difficulty),
        Choices = question.Choices
            .OrderBy(choice => choice.Id)
            .Select(choice => new AssessmentChoiceAdminViewModel { Text = choice.Text, IsCorrect = choice.IsCorrect })
            .ToList()
    };

    private static string ToArabicLabel(AssessmentQuestionDifficulty difficulty) => difficulty switch
    {
        AssessmentQuestionDifficulty.Easy => "سهل",
        AssessmentQuestionDifficulty.Medium => "متوسط",
        _ => "صعب"
    };
}
