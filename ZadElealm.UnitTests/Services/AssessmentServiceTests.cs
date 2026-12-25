using Moq;
using Xunit;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Core.ServiceDto;
using ZadElealm.Core.Specifications;
using ZadElealm.Service.AppServices;

namespace ZadElealm.UnitTests.Services;

public class AssessmentServiceTests
{
    private const string UserId = "student-1";
    private const int AssessmentId = 7;
    private const int CategoryId = 3;

    private readonly List<string> _calls = [];
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IEnrollmentReadRepository> _enrollments = new();
    private readonly Mock<ICertificateService> _certificates = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly Mock<ICertificateFileStorage> _files = new();
    private readonly Mock<IGenericRepository<Assessment>> _assessmentRepository = new();
    private readonly Mock<IGenericRepository<AssessmentProgress>> _progressRepository = new();
    private readonly Mock<IGenericRepository<Certificate>> _certificateRepository = new();

    public AssessmentServiceTests()
    {
        _unitOfWork.Setup(u => u.Repository<Assessment>()).Returns(_assessmentRepository.Object);
        _unitOfWork.Setup(u => u.Repository<AssessmentProgress>()).Returns(_progressRepository.Object);
        _unitOfWork.Setup(u => u.Repository<Certificate>()).Returns(_certificateRepository.Object);
        _unitOfWork.Setup(u => u.Complete(It.IsAny<CancellationToken>())).Callback(() => _calls.Add("save")).ReturnsAsync(1);
        _unitOfWork.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>())).Callback(() => _calls.Add("begin")).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>())).Callback(() => _calls.Add("commit")).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Callback(() => _calls.Add("rollback")).Returns(Task.CompletedTask);
        _progressRepository.Setup(r => r.AddAsync(It.IsAny<AssessmentProgress>(), It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("add-progress")).Returns(Task.CompletedTask);
        _progressRepository.Setup(r => r.Update(It.IsAny<AssessmentProgress>()))
            .Callback(() => _calls.Add("update-progress"));
        _certificateRepository.Setup(r => r.AddAsync(It.IsAny<Certificate>(), It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("add-certificate")).Returns(Task.CompletedTask);
        _files.Setup(f => f.DeletePrivateFileIfExists(It.IsAny<string?>()))
            .Callback<string?>(name => _calls.Add($"delete-file:{name}"));
        _enrollments.Setup(e => e.GetCompletedCourseCategoryIdsAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<int> { CategoryId });
        SetupCertificate(new ApiDataResponse(200, new Certificate { PdfUrl = "c.pdf" }));
        SetupNotification(new ApiDataResponse(200, null, "ok"));
    }

    // ---- loading and eligibility ----

    [Theory]
    [InlineData("", AssessmentId)]
    [InlineData(UserId, 0)]
    public async Task Get_rejects_invalid_identifiers(string userId, int assessmentId)
        => AssertError(await Service().GetAssessmentAsync(userId, assessmentId), 400, "بيانات الاختبار غير صالحة");

    [Fact]
    public async Task Get_reports_a_missing_assessment()
        => AssertError(await Service().GetAssessmentAsync(UserId, AssessmentId), 404, "الاختبار غير موجود");

    [Fact]
    public async Task Get_requires_a_completed_course_in_the_category()
    {
        Given(BuildAssessment(Form(1)));
        _enrollments.Setup(e => e.GetCompletedCourseCategoryIdsAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<int> { CategoryId + 1 });

        AssertError(await Service().GetAssessmentAsync(UserId, AssessmentId), 403,
            "أكمل جميع دروس دورة واحدة في هذا التصنيف لفتح الاختبار");
    }

    [Fact]
    public async Task Get_reports_an_already_passed_assessment()
    {
        Given(BuildAssessment(Form(1)), new AssessmentProgress { IsCompleted = true });

        AssertError(await Service().GetAssessmentAsync(UserId, AssessmentId), 409, "تم اجتياز الاختبار مسبقًا");
    }

    // ---- form selection ----

    public static TheoryData<string> UnusableForms => new() { "inactive", "empty", "one-choice", "no-correct", "two-correct" };

    [Theory]
    [MemberData(nameof(UnusableForms))]
    public async Task Get_ignores_forms_that_cannot_be_answered(string defect)
    {
        var form = Form(1);
        var question = form.Questions.First();
        switch (defect)
        {
            case "inactive": form.IsActive = false; break;
            case "empty": form.Questions.Clear(); break;
            case "one-choice": question.Choices = [question.Choices.Single(choice => choice.IsCorrect)]; break;
            case "no-correct": question.Choices.Single(choice => choice.IsCorrect).IsCorrect = false; break;
            case "two-correct": question.Choices.First(choice => !choice.IsCorrect).IsCorrect = true; break;
        }
        Given(BuildAssessment(form));

        AssertError(await Service().GetAssessmentAsync(UserId, AssessmentId), 409, "لا يوجد نموذج متاح للاختبار حاليًا");
    }

    // The expected numbers come from the shipped hash: changing them would move students to another form.
    [Theory]
    [InlineData("student-1")]
    [InlineData("student-2")]
    [InlineData("student-3")]
    [InlineData("student-4")]
    public async Task Get_assigns_a_stable_form_from_the_student_and_assessment(string userId)
    {
        _enrollments.Setup(e => e.GetCompletedCourseCategoryIdsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<int> { CategoryId });
        Given(BuildAssessment(Form(3), Form(1), Form(2)));
        AssessmentProgress? added = null;
        _progressRepository.Setup(r => r.AddAsync(It.IsAny<AssessmentProgress>(), It.IsAny<CancellationToken>()))
            .Callback<AssessmentProgress, CancellationToken>((progress, _) => added = progress).Returns(Task.CompletedTask);

        await Service().GetAssessmentAsync(userId, AssessmentId);

        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{AssessmentId}:{userId}"));
        Assert.Equal((int)(BitConverter.ToUInt32(hash, 0) % 3) + 1, added!.AssessmentFormId);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Get_keeps_the_form_the_student_already_has(int formId)
    {
        Given(BuildAssessment(Form(1), Form(2), Form(3)), ActiveAttempt(formId));

        var dto = Data<AssessmentDto>(await Service().GetAssessmentAsync(UserId, AssessmentId));

        Assert.Equal(formId * 10 + 1, dto.Questions[0].Id);
    }

    // ---- attempts ----

    [Fact]
    public async Task Get_starts_a_first_attempt_and_returns_ordered_questions()
    {
        Given(BuildAssessment(Form(1)));
        AssessmentProgress? added = null;
        _progressRepository.Setup(r => r.AddAsync(It.IsAny<AssessmentProgress>(), It.IsAny<CancellationToken>()))
            .Callback<AssessmentProgress, CancellationToken>((progress, _) => { added = progress; _calls.Add("add-progress"); })
            .Returns(Task.CompletedTask);

        var dto = Data<AssessmentDto>(await Service().GetAssessmentAsync(UserId, AssessmentId));

        Assert.Equal(["add-progress", "save"], _calls);
        Assert.Equal((UserId, AssessmentId, 1, 0),
            (added!.AppUserId, added.AssessmentId, added.AssessmentFormId, added.Score));
        Assert.Equal(added.AttemptStartedAtUtc, added.CreatedAt);
        Assert.Equal(TimeSpan.FromMinutes(20), added.AttemptExpiresAtUtc - added.AttemptStartedAtUtc);
        Assert.Equal(added.AttemptStartedAtUtc, dto.AttemptStartedAtUtc);
        Assert.Equal(added.AttemptExpiresAtUtc, dto.AttemptExpiresAtUtc);
        Assert.Equal((AssessmentId, "الفقه", "وصف", 50, 20),
            (dto.Id, dto.Name, dto.Description, dto.PassingScore, dto.DurationMinutes));
        Assert.Equal([11, 12, 13, 14], dto.Questions.Select(question => question.Id));
        Assert.Equal([111, 112], dto.Questions[0].Choices.Select(choice => choice.Id));
    }

    [Fact]
    public async Task Get_resumes_an_attempt_that_is_still_open()
    {
        var progress = ActiveAttempt(1);
        var (started, expires) = (progress.AttemptStartedAtUtc, progress.AttemptExpiresAtUtc);
        Given(BuildAssessment(Form(1)), progress);

        var dto = Data<AssessmentDto>(await Service().GetAssessmentAsync(UserId, AssessmentId));

        Assert.Empty(_calls);
        Assert.Equal((started, expires), (dto.AttemptStartedAtUtc, dto.AttemptExpiresAtUtc));
    }

    [Theory]
    [InlineData("not-started")]
    [InlineData("no-expiry")]
    [InlineData("submitted")]
    [InlineData("expired")]
    public async Task Get_restarts_an_attempt_that_is_over(string state)
    {
        var progress = ActiveAttempt(1);
        progress.Score = 40;
        switch (state)
        {
            case "not-started": progress.AttemptStartedAtUtc = null; break;
            case "no-expiry": progress.AttemptExpiresAtUtc = null; break;
            case "submitted": progress.AttemptSubmittedAtUtc = DateTime.UtcNow.AddMinutes(-1); break;
            case "expired": progress.AttemptExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1); break;
        }
        Given(BuildAssessment(Form(1)), progress);

        Data<AssessmentDto>(await Service().GetAssessmentAsync(UserId, AssessmentId));

        Assert.Equal(["update-progress", "save"], _calls);
        Assert.Null(progress.AttemptSubmittedAtUtc);
        Assert.Equal(40, progress.Score);
        Assert.Equal(TimeSpan.FromMinutes(20), progress.AttemptExpiresAtUtc - progress.AttemptStartedAtUtc);
        Assert.True(progress.AttemptStartedAtUtc > DateTime.UtcNow.AddMinutes(-1));
    }

    [Theory]
    [InlineData("none", "ابدأ الاختبار أولًا قبل إرسال الإجابات")]
    [InlineData("not-started", "ابدأ الاختبار أولًا قبل إرسال الإجابات")]
    [InlineData("completed", "تم اجتياز الاختبار مسبقًا")]
    [InlineData("submitted", "تم تسليم هذه المحاولة بالفعل")]
    [InlineData("expired", "انتهى وقت المحاولة. افتح الاختبار لبدء محاولة جديدة")]
    public async Task Submit_requires_an_open_attempt(string state, string message)
    {
        var progress = state == "none" ? null : ActiveAttempt(1);
        switch (state)
        {
            case "not-started": progress!.AttemptStartedAtUtc = null; break;
            case "completed": progress!.IsCompleted = true; break;
            case "submitted": progress!.AttemptSubmittedAtUtc = DateTime.UtcNow; break;
            case "expired": progress!.AttemptExpiresAtUtc = DateTime.UtcNow.AddSeconds(-35); break;
        }
        Given(BuildAssessment(Form(1)), progress);

        AssertError(await Submit((11, 111)), 409, message);
        Assert.Empty(_calls);
    }

    [Fact]
    public async Task Submit_accepts_answers_within_the_grace_period()
    {
        var progress = ActiveAttempt(1);
        progress.AttemptExpiresAtUtc = DateTime.UtcNow.AddSeconds(-10);
        Given(BuildAssessment(Form(1)), progress);

        Assert.Equal(200, (await Submit()).StatusCode);
    }

    // ---- answers and grading ----

    [Fact]
    public async Task Submit_requires_answers()
        => AssertError(
            await Service().SubmitAssessmentAsync(UserId, AssessmentId, new AssessmentSubmissionDto { StudentAnswers = null! }),
            400, "إجابات الاختبار مطلوبة");

    public static TheoryData<int[], string> InvalidAnswers => new()
    {
        { [0, 111], "إجابات الاختبار غير صالحة" },
        { [11, 0], "إجابات الاختبار غير صالحة" },
        { [11, 111, 11, 112], "إجابات الاختبار غير صالحة" },
        { [11, 111, 12, 121, 13, 131, 14, 141, 15, 151], "إجابات الاختبار غير صالحة" },
        { [99, 111], "إحدى الإجابات لا تنتمي إلى هذا الاختبار" },
        { [11, 121], "إحدى الإجابات لا تنتمي إلى هذا الاختبار" }
    };

    [Theory]
    [MemberData(nameof(InvalidAnswers))]
    public async Task Submit_rejects_answers_that_do_not_fit_the_form(int[] pairs, string message)
    {
        Given(BuildAssessment(Form(1)), ActiveAttempt(1));

        AssertError(await Submit(pairs.Chunk(2).Select(pair => (pair[0], pair[1])).ToArray()), 400, message);
        Assert.Empty(_calls);
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 25, false)]
    [InlineData(2, 50, true)]
    [InlineData(4, 100, true)]
    public async Task Submit_grades_against_the_passing_score(int correct, int score, bool passed)
    {
        var progress = ActiveAttempt(1);
        Given(BuildAssessment(Form(1)), progress);

        var response = await Submit(Enumerable.Range(1, correct).Select(i => (10 + i, 101 + i * 10)).ToArray());

        var result = Data<AssessmentResultDto>(response);
        Assert.Equal(passed ? "تهانينا! لقد اجتزت الاختبار بنجاح" : "تم تسليم الاختبار", response.Message);
        Assert.Equal(("الفقه", score, passed, 4, correct),
            (result.AssessmentName, result.Score, result.IsCompleted, result.TotalQuestions, result.CorrectAnswers));
        Assert.Equal(progress.AttemptSubmittedAtUtc, result.Date);
        Assert.Equal((score, passed), (progress.Score, progress.IsCompleted));
    }

    [Fact]
    public async Task Submit_keeps_the_best_earlier_score_but_reports_this_attempt()
    {
        var progress = ActiveAttempt(1);
        progress.Score = 45;
        Given(BuildAssessment(Form(1)), progress);

        var result = Data<AssessmentResultDto>(await Submit((11, 111)));

        Assert.Equal((45, 25), (progress.Score, result.Score));
        Assert.Equal(["begin", "update-progress", "save", "commit"], _calls);
    }

    // ---- completion ----

    [Fact]
    public async Task Passing_saves_the_certificate_before_the_notification_inside_the_transaction()
    {
        GivenPassingAttempt();
        NotificationServiceDto? sent = null;
        _notifications.Setup(n => n.SendNotificationAsync(It.IsAny<NotificationServiceDto>()))
            .Callback<NotificationServiceDto>(dto => { sent = dto; _calls.Add("notify"); })
            .ReturnsAsync(new ApiDataResponse(200, null, "ok"));

        Assert.Equal(200, (await SubmitPassing()).StatusCode);

        Assert.Equal(["begin", "update-progress", "save", "certificate", "add-certificate", "save", "notify", "commit"], _calls);
        Assert.Equal(("مبارك على اجتيازك!", UserId), (sent!.Title, sent.UserId));
        Assert.Equal("لقد اجتزت الفقه بنجاح، وأصبحت شهادتك متاحة في قسم الشهادات.", sent.Description);
    }

    [Fact]
    public async Task A_failed_certificate_rolls_back()
    {
        GivenPassingAttempt();
        SetupCertificate(new ApiDataResponse(500, null, "x"));

        AssertError(await SubmitPassing(), 500, "تعذر إنشاء شهادة الاختبار");
        Assert.Equal(["begin", "update-progress", "save", "certificate", "delete-file:", "rollback"], _calls);
    }

    [Fact]
    public async Task A_failed_notification_deletes_the_file_and_rolls_back()
    {
        GivenPassingAttempt();
        SetupNotification(new ApiDataResponse(500, null, "x"));

        AssertError(await SubmitPassing(), 500, "تعذر إنشاء إشعار الشهادة");
        Assert.Equal(["begin", "update-progress", "save", "certificate", "add-certificate", "save", "notify",
            "delete-file:c.pdf", "rollback"], _calls);
    }

    [Fact]
    public async Task An_exception_after_the_certificate_deletes_the_file_and_rolls_back()
    {
        GivenPassingAttempt();
        _notifications.Setup(n => n.SendNotificationAsync(It.IsAny<NotificationServiceDto>()))
            .ThrowsAsync(new InvalidOperationException("x"));

        AssertError(await SubmitPassing(), 500, "حدث خطأ أثناء حفظ نتيجة الاختبار");
        Assert.Equal(["delete-file:c.pdf", "delete-file:", "rollback"], _calls.TakeLast(3));
        Assert.DoesNotContain("commit", _calls);
    }

    // ---- listing ----

    [Fact]
    public async Task List_requires_a_user()
        => AssertError(await Service().GetAvailableAssessmentsAsync(" "), 400, "بيانات المستخدم غير صالحة");

    [Fact]
    public async Task List_combines_eligibility_and_best_score()
    {
        var submitted = BuildAssessment(Form(1));
        var opened = BuildAssessment(Form(1));
        opened.Id = 8;
        opened.CategoryId = CategoryId + 1;
        _assessmentRepository.Setup(r => r.GetAllWithSpecNoTrackingAsync(It.IsAny<ISpecification<Assessment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([submitted, opened]);
        _progressRepository.Setup(r => r.GetAllWithSpecNoTrackingAsync(It.IsAny<ISpecification<AssessmentProgress>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new AssessmentProgress { AssessmentId = 7, Score = 70, IsCompleted = true, AttemptSubmittedAtUtc = DateTime.UtcNow },
                new AssessmentProgress { AssessmentId = 8, Score = 0 }]);

        var list = Data<List<AssessmentSummaryDto>>(await Service().GetAvailableAssessmentsAsync(UserId));

        Assert.Equal([(7, true, true, (int?)70), (8, false, false, null)],
            list.Select(item => (item.Id, item.IsEligible, item.IsCompleted, item.BestScore)));
        Assert.All(list, item => Assert.Equal("تصنيف", item.CategoryName));
    }

    // ---- helpers ----

    private AssessmentService Service()
        => new(_unitOfWork.Object, _enrollments.Object, _certificates.Object, _notifications.Object, _files.Object);

    private Task<ApiDataResponse> Submit(params (int Question, int Choice)[] answers)
        => Service().SubmitAssessmentAsync(UserId, AssessmentId, new AssessmentSubmissionDto
        {
            StudentAnswers = answers
                .Select(answer => new StudentAnswerDto { QuestionId = answer.Question, ChoiceId = answer.Choice })
                .ToList()
        });

    private Task<ApiDataResponse> SubmitPassing() => Submit((11, 111), (12, 121));

    private void GivenPassingAttempt() => Given(BuildAssessment(Form(1)), ActiveAttempt(1));

    private void Given(Assessment assessment, AssessmentProgress? progress = null)
    {
        _assessmentRepository.Setup(r => r.GetEntityWithSpecNoTrackingAsync(It.IsAny<ISpecification<Assessment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(assessment);
        _progressRepository.Setup(r => r.GetEntityWithSpecAsync(It.IsAny<ISpecification<AssessmentProgress>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress!);
    }

    private void SetupCertificate(ApiDataResponse response)
        => _certificates.Setup(c => c.GenerateAndSaveAssessmentCertificate(UserId, AssessmentId))
            .Callback(() => _calls.Add("certificate")).ReturnsAsync(response);

    private void SetupNotification(ApiDataResponse response)
        => _notifications.Setup(n => n.SendNotificationAsync(It.IsAny<NotificationServiceDto>()))
            .Callback(() => _calls.Add("notify")).ReturnsAsync(response);

    private static AssessmentProgress ActiveAttempt(int formId) => new()
    {
        AssessmentId = AssessmentId,
        AppUserId = UserId,
        AssessmentFormId = formId,
        AttemptStartedAtUtc = DateTime.UtcNow.AddMinutes(-5),
        AttemptExpiresAtUtc = DateTime.UtcNow.AddMinutes(15)
    };

    private static Assessment BuildAssessment(params AssessmentForm[] forms) => new()
    {
        Id = AssessmentId,
        Name = "الفقه",
        Description = "وصف",
        PassingScore = 50,
        DurationMinutes = 20,
        CategoryId = CategoryId,
        Category = new Category { Name = "تصنيف" },
        Forms = forms.ToList()
    };

    // Form n holds questions n1..n4, stored in reverse order; choice "<question>1" is the correct one.
    private static AssessmentForm Form(int id) => new()
    {
        Id = id,
        Questions = Enumerable.Range(1, 4).Reverse().Select(order => new AssessmentQuestion
        {
            Id = id * 10 + order,
            Text = $"Q{order}",
            DisplayOrder = order,
            Choices =
            [
                new AssessmentChoice { Id = (id * 10 + order) * 10 + 2, Text = "خطأ" },
                new AssessmentChoice { Id = (id * 10 + order) * 10 + 1, Text = "صواب", IsCorrect = true }
            ]
        }).ToList()
    };

    private static T Data<T>(ApiDataResponse response)
    {
        Assert.Equal(200, response.StatusCode);
        return Assert.IsType<T>(response.Data);
    }

    private static void AssertError(ApiDataResponse response, int status, string message)
    {
        Assert.Equal((status, message), (response.StatusCode, response.Message));
        Assert.Null(response.Data);
    }
}
