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

public class QuizServiceResultTests
{
    private const string UserId = "student-1";

    private readonly List<string> _calls = [];
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICertificateService> _certificates = new();
    private readonly Mock<IVideoProgressService> _videoProgress = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly Mock<IGenericRepository<Quiz>> _quizRepository = new();
    private readonly Mock<IGenericRepository<Progress>> _progressRepository = new();
    private readonly Mock<IGenericRepository<Certificate>> _certificateRepository = new();

    public QuizServiceResultTests()
    {
        _unitOfWork.Setup(u => u.Repository<Quiz>()).Returns(_quizRepository.Object);
        _unitOfWork.Setup(u => u.Repository<Progress>()).Returns(_progressRepository.Object);
        _unitOfWork.Setup(u => u.Repository<Certificate>()).Returns(_certificateRepository.Object);
        _videoProgress.Setup(v => v.CheckCourseCompletionEligibilityAsync(UserId, 5, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _certificates.Setup(c => c.GenerateAndSaveCertificate(UserId, 1))
            .Callback(() => _calls.Add("certificate"))
            .ReturnsAsync(new ApiDataResponse(200, new Certificate { PdfUrl = "c.pdf" }));
        _notifications.Setup(n => n.SendNotificationAsync(It.IsAny<NotificationServiceDto>()))
            .Callback(() => _calls.Add("notify")).ReturnsAsync(new ApiDataResponse(200, null, "ok"));
        _certificateRepository.Setup(r => r.AddAsync(It.IsAny<Certificate>(), It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("add-certificate")).Returns(Task.CompletedTask);
        GivenQuiz(BuildQuiz(5));
    }

    [Theory]
    [InlineData(2, 40, false, "تم تسليم الاختبار")]
    [InlineData(3, 60, true, "تهانينا! لقد اجتزت الاختبار بنجاح")]
    public async Task Result_describes_every_question(int correct, int score, bool passed, string message)
    {
        // Questions 1..correct are right, the next one is wrong, the rest are left unanswered.
        var answers = Enumerable.Range(1, correct).Select(id => (id, id * 10 + 1))
            .Append((correct + 1, (correct + 1) * 10 + 2)).ToArray();
        var earlier = new Progress { Score = 50, CreatedAt = new DateTime(2025, 1, 2) };
        _progressRepository.Setup(r => r.GetEntityWithSpecAsync(It.IsAny<ISpecification<Progress>>(), It.IsAny<CancellationToken>())).ReturnsAsync(earlier);

        var response = await Submit(answers);

        Assert.Equal((200, message), (response.StatusCode, response.Message));
        var result = Assert.IsType<QuizResultDto>(response.Data);
        Assert.Equal(("Quiz", score, passed, 5, correct, 4 - correct),
            (result.QuizName, result.Score, result.IsCompleted, result.TotalQuestions, result.CorrectAnswers, result.UnansweredQuestions));
        Assert.Equal(earlier.CreatedAt, result.Date);
        Assert.Equal(Math.Max(50, score), earlier.Score);
        Assert.Equal(
            Enumerable.Range(1, 5).Select(id => (id, $"Q{id}", id <= correct,
                id <= correct ? id * 10 + 1 : id == correct + 1 ? id * 10 + 2 : 0, passed ? id * 10 + 1 : (int?)null)),
            result.QuestionResults.Select(item =>
                (item.QuestionId, item.QuestionText, item.IsCorrect, item.SelectedChoice, item.CorrectChoice)));
    }

    [Fact]
    public async Task Passing_notifies_before_saving_the_certificate()
    {
        await Submit((1, 11), (2, 21), (3, 31));

        Assert.Equal(["certificate", "notify", "add-certificate"], _calls);
    }

    public static TheoryData<int[], string> InvalidAnswers => new()
    {
        { [1, 0], "بيانات الإجابات غير صالحة" },
        { [1, 11, 1, 12, 2, 21, 2, 22], "تم تقديم إجابتين أو أكثر لنفس السؤال: 1, 2" },
        { [9, 11], "السؤال غير موجود: 9" },
        { [1, 21], "الخيار غير صالح للسؤال: 1" }
    };

    [Theory]
    [MemberData(nameof(InvalidAnswers))]
    public async Task Invalid_answers_are_explained(int[] pairs, string message)
        => AssertError(await Submit(pairs.Chunk(2).Select(pair => (pair[0], pair[1])).ToArray()), 400, message);

    [Fact]
    public async Task A_quiz_without_questions_is_explained()
    {
        GivenQuiz(BuildQuiz(0));
        AssertError(await Submit(), 400, "الاختبار لا يحتوي على أسئلة");
    }

    [Fact]
    public async Task Missing_answers_count_as_an_empty_submission()
    {
        var response = await Service().SubmitQuizAsync(UserId, new QuizSubmissionDto { QuizId = 1, StudentAnswers = null! });

        Assert.Equal(5, Assert.IsType<QuizResultDto>(response.Data).UnansweredQuestions);
    }

    [Theory]
    [InlineData("null", "بيانات الاختبار مطلوبة")]
    [InlineData("course", "بيانات الاختبار غير مكتملة")]
    [InlineData("no-questions", "بيانات الاختبار غير مكتملة")]
    [InlineData("question-text", "يجب أن يحتوي كل سؤال على خيارين على الأقل")]
    [InlineData("one-choice", "يجب أن يحتوي كل سؤال على خيارين على الأقل")]
    [InlineData("index", "الإجابة الصحيحة غير موجودة في الخيارات")]
    [InlineData("choice-text", "نصوص الخيارات مطلوبة")]
    public async Task Creating_an_invalid_quiz_is_explained(string defect, string message)
    {
        var question = new CreateQuestionDto
        {
            Text = "Q",
            CorrectChoiceIndex = 0,
            Choices = [new CreateChoiceDto { Text = "A" }, new CreateChoiceDto { Text = "B" }]
        };
        var quiz = new CreateQuizDto { CourseId = 5, Name = "N", Description = "D", Questions = [question] };
        switch (defect)
        {
            case "null": quiz = null!; break;
            case "course": quiz.CourseId = 0; break;
            case "no-questions": quiz.Questions.Clear(); break;
            case "question-text": question.Text = " "; break;
            case "one-choice": question.Choices.RemoveAt(1); break;
            case "index": question.CorrectChoiceIndex = 2; break;
            case "choice-text": question.Choices[1].Text = ""; break;
        }

        var response = await Service().CreateQuizAsync(quiz);

        Assert.Equal((400, message), (response.StatusCode, response.Message));
    }

    private QuizService Service()
        => new(_unitOfWork.Object, _certificates.Object, _videoProgress.Object, _notifications.Object,
            Mock.Of<ICertificateFileStorage>());

    private Task<ApiDataResponse> Submit(params (int Question, int Choice)[] answers)
        => Service().SubmitQuizAsync(UserId, new QuizSubmissionDto
        {
            QuizId = 1,
            StudentAnswers = answers
                .Select(answer => new StudentAnswerDto { QuestionId = answer.Question, ChoiceId = answer.Choice })
                .ToList()
        });

    private void GivenQuiz(Quiz quiz)
        => _quizRepository.Setup(r => r.GetEntityWithSpecNoTrackingAsync(It.IsAny<ISpecification<Quiz>>(), It.IsAny<CancellationToken>())).ReturnsAsync(quiz);

    // Question n has choices n1 (correct) and n2.
    private static Quiz BuildQuiz(int questions) => new()
    {
        Id = 1,
        CourseId = 5,
        Name = "Quiz",
        Questions = Enumerable.Range(1, questions).Select(id => new Question
        {
            Id = id,
            Text = $"Q{id}",
            CorrectChoiceId = id * 10 + 1,
            Choices = [new Choice { Id = id * 10 + 1 }, new Choice { Id = id * 10 + 2 }]
        }).ToList()
    };

    private static void AssertError(ApiDataResponse response, int status, string message)
        => Assert.Equal((status, message), (response.StatusCode, response.Message));
}
