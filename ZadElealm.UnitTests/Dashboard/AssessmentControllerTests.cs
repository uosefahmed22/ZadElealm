using AdminDashboard.Controllers;
using AdminDashboard.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using ZadElealm.Core.Models;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class AssessmentControllerTests : DashboardTestBase
{
    [Fact]
    public async Task Index_ListsAssessmentsByNameWithFormAndQuestionTotals()
    {
        await SeedAsync();

        var model = GetModel<AssessmentDashboardIndexViewModel>(await CreateController().Index());

        Assert.Equal(["أ", "ب"], model.Assessments.Select(item => item.Name));
        var item = model.Assessments[1];
        Assert.Equal(1, item.Id);
        Assert.Equal("وصف", item.Description);
        Assert.Equal("الفقه", item.CategoryName);
        Assert.Equal(70, item.PassingScore);
        Assert.Equal(25, item.DurationMinutes);
        Assert.True(item.IsActive);
        Assert.Equal(2, item.FormCount);
        Assert.Equal(4, item.QuestionCount);
        Assert.Equal(0, model.Assessments[0].FormCount);
    }

    [Fact]
    public async Task Details_OrdersFormsQuestionsAndChoicesAndTranslatesDifficulty()
    {
        await SeedAsync();

        var model = GetModel<AssessmentDashboardDetailsViewModel>(await CreateController().Details(1));

        Assert.Equal("ب", model.Name);
        Assert.Equal("الفقه", model.CategoryName);
        Assert.Equal(["A", "B"], model.Forms.Select(form => form.InternalCode));
        Assert.Equal([false, true], model.Forms.Select(form => form.IsActive));
        var questions = model.Forms[0].Questions;
        Assert.Equal([1, 2, 3], questions.Select(question => question.DisplayOrder));
        Assert.Equal(["سهل", "متوسط", "صعب"], questions.Select(question => question.Difficulty));
        Assert.Equal(["الأول", "الثاني"], questions[0].Choices.Select(choice => choice.Text));
        Assert.Equal([false, true], questions[0].Choices.Select(choice => choice.IsCorrect));
    }

    [Fact]
    public async Task Details_ShowsInactiveAssessments()
    {
        await SeedAsync();

        var model = GetModel<AssessmentDashboardDetailsViewModel>(await CreateController().Details(2));

        Assert.False(model.IsActive);
    }

    [Fact]
    public async Task ToggleActive_SavesTheNewStateAndTellsTheAdmin()
    {
        await SeedAsync();
        var controller = CreateController();

        var result = Assert.IsType<RedirectToActionResult>(await controller.ToggleActive(1));

        Assert.Equal("Index", result.ActionName);
        Assert.Equal("تم إيقاف الاختبار عن الطلاب.", controller.TempData["Success"]);
        Assert.False(await IsActiveAsync(1));

        await controller.ToggleActive(1);

        Assert.Equal("تم تفعيل الاختبار للطلاب.", controller.TempData["Success"]);
        Assert.True(await IsActiveAsync(1));
    }

    [Fact]
    public async Task MissingAssessment_ReturnsNotFound()
    {
        var controller = CreateController();

        Assert.IsType<NotFoundResult>(await controller.Details(99));
        Assert.IsType<NotFoundResult>(await controller.ToggleActive(99));
        Assert.Empty(controller.TempData);
    }

    private AssessmentController CreateController()
        => new(CreateMediator())
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
        };

    private Task<bool> IsActiveAsync(int id)
        => DbContext.Set<Assessment>().AsNoTracking().Where(item => item.Id == id).Select(item => item.IsActive).SingleAsync();

    private static TModel GetModel<TModel>(IActionResult result)
        => Assert.IsType<TModel>(Assert.IsType<ViewResult>(result).Model);

    private async Task SeedAsync()
    {
        DbContext.Categories.Add(new Category { Id = 1, Name = "الفقه", Description = "وصف", ImageUrl = "c.jpg" });
        DbContext.Add(new Assessment { Id = 2, Name = "أ", Description = "وصف", CategoryId = 1, IsActive = false });
        DbContext.Add(new Assessment
        {
            Id = 1,
            Name = "ب",
            Description = "وصف",
            CategoryId = 1,
            PassingScore = 70,
            DurationMinutes = 25,
            Forms =
            [
                new AssessmentForm { InternalCode = "B", Questions = [Question(1, AssessmentQuestionDifficulty.Easy)] },
                new AssessmentForm
                {
                    InternalCode = "A",
                    IsActive = false,
                    Questions =
                    [
                        Question(3, AssessmentQuestionDifficulty.Hard),
                        Question(1, AssessmentQuestionDifficulty.Easy),
                        Question(2, AssessmentQuestionDifficulty.Medium)
                    ]
                }
            ]
        });
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
    }

    private static AssessmentQuestion Question(int order, AssessmentQuestionDifficulty difficulty) => new()
    {
        Text = $"سؤال {order}",
        DisplayOrder = order,
        Difficulty = difficulty,
        Choices =
        [
            new AssessmentChoice { Text = "الأول" },
            new AssessmentChoice { Text = "الثاني", IsCorrect = true }
        ]
    };
}
