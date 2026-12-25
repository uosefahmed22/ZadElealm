using AdminDashboard.Controllers;
using AdminDashboard.Models;
using AdminDashboard.Services.QuizWriting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;
using ZadElealm.Core.Models;
using ZadElealm.Core.Service;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class CourseQuizControllerTests : DashboardTestBase
{
    private readonly StubQuizWriter _writer = new();

    [Fact]
    public async Task Edit_StartsEmptyAndNamesTheCourse()
    {
        await SeedCourseAsync();

        var page = await PageAsync();

        Assert.Equal("شرح الزكاة", page.CourseName);
        Assert.Equal("الفقه", page.CategoryName);
        Assert.False(page.IsPublished);
        Assert.True(page.CanUseAi);
        Assert.Equal(1, page.Form.CourseId);
        Assert.Empty(page.Form.Questions);
    }

    [Fact]
    public async Task AMissingCourse_IsNotFoundAndSavesNothing()
    {
        Assert.IsType<NotFoundResult>(await Controller().Edit(9));
        Assert.IsType<NotFoundResult>(await Controller().Save(new CourseQuizForm { CourseId = 9 }));
        Assert.Equal(0, await DbContext.CourseQuizDrafts.CountAsync());
    }

    [Fact]
    public async Task Save_KeepsAnUnfinishedDraftAwayFromStudents()
    {
        await SeedCourseAsync();
        var form = Form(3);
        form.Questions[1].CorrectIndex = null;

        await Controller().Save(form);
        await Controller().Save(form);

        var page = await PageAsync();
        Assert.Equal("الزكاة", page.Form.Topic);
        Assert.Equal(["سؤال 1", "سؤال 2", "سؤال 3"], page.Form.Questions.Select(question => question.Text));
        Assert.Null(page.Form.Questions[1].CorrectIndex);
        Assert.Equal(1, await DbContext.CourseQuizDrafts.CountAsync());
        Assert.Equal(0, await DbContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task WriteQuestions_FillsTheEmptyPlacesAndKeepsTheRest()
    {
        await SeedCourseAsync();
        var form = Form(3);
        form.Questions[1].Text = " ";

        await Controller().WriteQuestions(form);

        Assert.Equal(18, _writer.AskedFor);
        Assert.Equal(["سؤال 1", "سؤال 3"], _writer.Existing);
        var page = await PageAsync();
        Assert.Equal(20, page.Form.Questions.Count);
        Assert.Equal(["سؤال 1", "سؤال 3", "جديد 1"], page.Form.Questions.Take(3).Select(question => question.Text));
        Assert.Equal(0, await DbContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task WriteQuestions_WhenTheAiFails_KeepsWhatWasTyped()
    {
        await SeedCourseAsync();
        _writer.Failure = new QuizWriterException("مشغولة");
        var controller = Controller();

        await controller.WriteQuestions(Form(2));

        Assert.Equal("مشغولة", controller.TempData["Error"]);
        Assert.Equal(2, (await PageAsync()).Form.Questions.Count);
    }

    [Fact]
    public async Task WriteQuestions_NeedsATopicAndAnEmptyPlace()
    {
        await SeedCourseAsync();
        var withoutTopic = Form(0);
        withoutTopic.Topic = null;

        await Controller().WriteQuestions(withoutTopic);
        await Controller().WriteQuestions(Form(20));

        Assert.Equal(0, _writer.AskedFor);
    }

    [Fact]
    public async Task SuggestTopic_ReadsTheLessonNamesAndSavesTheTopic()
    {
        await SeedCourseAsync();

        await Controller().SuggestTopic(new CourseQuizForm { CourseId = 1 });

        Assert.Equal(["زكاة الذهب", "زكاة الزروع"], _writer.Course!.Lessons);
        Assert.Equal("أحكام الزكاة", (await PageAsync()).Form.Topic);
    }

    [Fact]
    public async Task Publish_ShowsTheReviewedDraftToStudents()
    {
        await SeedCourseAsync();

        await Controller().Publish(Form(20, reviewed: true));

        var quiz = await DbContext.Quizzes.AsNoTracking().Include(item => item.Questions).ThenInclude(item => item.Choices).SingleAsync();
        Assert.Equal("الاختبار العام في الزكاة", quiz.Name);
        Assert.Contains("أسئلة عامة في الزكاة", quiz.Description);
        Assert.Equal(20, quiz.Questions.Count);
        Assert.All(quiz.Questions, question => Assert.Equal(
            "الثالثة", question.Choices.Single(choice => choice.Id == question.CorrectChoiceId).Text));
        var page = await PageAsync();
        Assert.True(page.IsPublished);
        Assert.False(page.HasUnpublishedChanges);
    }

    [Fact]
    public async Task Publish_RefusesAnUnreviewedOrUnfinishedDraft()
    {
        await SeedCourseAsync();
        var withoutAnswer = Form(20, reviewed: true);
        withoutAnswer.Questions[4].CorrectIndex = null;
        var repeated = Form(20, reviewed: true);
        repeated.Questions[7].Text = repeated.Questions[0].Text;

        Assert.Contains("راجعت كل الأسئلة", await PublishErrorAsync(Form(20)));
        Assert.Contains("وفيه الآن ١٩", await PublishErrorAsync(Form(19, reviewed: true)));
        Assert.Equal("السؤال رقم ٥: حدد إجابته الصحيحة.", await PublishErrorAsync(withoutAnswer));
        Assert.Equal("السؤال رقم ٨: مكرر.", await PublishErrorAsync(repeated));
        Assert.Equal(0, await DbContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task PublishingAgain_ReplacesTheQuestionsOfTheSameQuiz()
    {
        await SeedCourseAsync();
        await Controller().Publish(Form(20, reviewed: true));
        var quizId = await DbContext.Quizzes.Select(quiz => quiz.Id).SingleAsync();
        var edited = Form(20, reviewed: true);
        edited.Questions[0].Text = "سؤال معدل";

        await Controller().Save(edited);
        Assert.True((await PageAsync()).HasUnpublishedChanges);
        Assert.False(await DbContext.Set<Question>().AnyAsync(question => question.Text == "سؤال معدل"));

        await Controller().Publish(edited);

        Assert.Equal(quizId, await DbContext.Quizzes.Select(quiz => quiz.Id).SingleAsync());
        var texts = await DbContext.Set<Question>().Select(question => question.Text).ToListAsync();
        Assert.Equal(20, texts.Count);
        Assert.Contains("سؤال معدل", texts);
        Assert.DoesNotContain("سؤال 1", texts);
    }

    [Fact]
    public async Task Edit_OpensAQuizPublishedBeforeThisPageExisted()
    {
        await SeedCourseAsync();
        var question = new Question { Text = "قديم", Choices = [new Choice { Text = "أ" }, new Choice { Text = "ب" }] };
        DbContext.Quizzes.Add(new Quiz { Name = "اختبار قديم", Description = "وصف", CourseId = 1, Questions = [question] });
        await DbContext.SaveChangesAsync();
        question.CorrectChoiceId = question.Choices[1].Id;
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();

        var page = await PageAsync();

        Assert.True(page.IsPublished);
        Assert.Null(page.Form.Topic);
        Assert.Equal(1, Assert.Single(page.Form.Questions).CorrectIndex);
    }

    private CourseQuizController Controller()
    {
        DbContext.ChangeTracker.Clear();
        return CreateController<CourseQuizController>(CreateServices(services =>
        {
            services.RemoveAll<IQuizWriter>();
            services.AddSingleton<IQuizWriter>(_writer);
            services.RemoveAll<ICertificateService>();
            services.AddSingleton(Mock.Of<ICertificateService>());
            services.RemoveAll<ICertificateFileStorage>();
            services.AddSingleton(Mock.Of<ICertificateFileStorage>());
        }));
    }

    private async Task<CourseQuizPageModel> PageAsync()
        => Assert.IsType<CourseQuizPageModel>(Assert.IsType<ViewResult>(await Controller().Edit(1)).Model);

    private async Task<string> PublishErrorAsync(CourseQuizForm form)
    {
        var controller = Controller();
        await controller.Publish(form);
        return Assert.IsType<string>(controller.TempData["Error"]);
    }

    private static CourseQuizForm Form(int questions, bool reviewed = false) => new()
    {
        CourseId = 1,
        Topic = "الزكاة",
        Reviewed = reviewed,
        Questions = Enumerable.Range(1, questions).Select(number => Question($"سؤال {number}")).ToList()
    };

    private static CourseQuizQuestion Question(string text)
        => new() { Text = text, Choices = ["الأولى", "الثانية", "الثالثة", "الرابعة"], CorrectIndex = 2 };

    private async Task SeedCourseAsync()
    {
        DbContext.Categories.Add(new Category { Id = 1, Name = "الفقه", Description = "وصف", ImageUrl = "c.jpg" });
        DbContext.Courses.Add(new Course
        {
            Id = 1,
            Name = "شرح الزكاة",
            Description = "وصف",
            Author = "الشيخ",
            CourseLanguage = "العربية",
            ImageUrl = "i.jpg",
            CategoryId = 1,
            Videos =
            [
                new Video { Id = 1, Title = "زكاة الذهب", Description = "", VideoUrl = "1", ThumbnailUrl = "1" },
                new Video { Id = 2, Title = "زكاة الزروع", Description = "", VideoUrl = "2", ThumbnailUrl = "2" }
            ]
        });
        await DbContext.SaveChangesAsync();
    }

    private sealed class StubQuizWriter : IQuizWriter
    {
        public bool IsConfigured => true;
        public int AskedFor { get; private set; }
        public IReadOnlyCollection<string> Existing { get; private set; } = [];
        public CourseOutline? Course { get; private set; }
        public QuizWriterException? Failure { get; set; }

        public Task<string?> SuggestTopicAsync(CourseOutline course, CancellationToken cancellationToken)
        {
            Course = course;
            return Task.FromResult<string?>("أحكام الزكاة");
        }

        public Task<IReadOnlyList<CourseQuizQuestion>> WriteQuestionsAsync(
            string topic, int count, IReadOnlyCollection<string> existingQuestions, CancellationToken cancellationToken)
        {
            if (Failure != null)
                throw Failure;

            AskedFor = count;
            Existing = existingQuestions;
            return Task.FromResult<IReadOnlyList<CourseQuizQuestion>>(
                Enumerable.Range(1, count).Select(number => Question($"جديد {number}")).ToList());
        }
    }
}
