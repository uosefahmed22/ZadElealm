using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ZadElealm.Core.Models;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;
using ZadElealm.Core.ServiceDto;
using ZadElealm.Repository.Data.Datbases;

namespace ZadElealm.IntegrationTests;

public class LearningJourneyTests : IClassFixture<ZadElealmApiFactory>
{
    private readonly ZadElealmApiFactory _factory;

    public LearningJourneyTests(ZadElealmApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Student_CompletesLearningJourney_InOrder_AndReceivesCertificate()
    {
        var seeded = await SeedLearningJourneyAsync();
        using var client = CreateAuthenticatedClient();

        var progressWithoutEnrollment = await UpdateProgressAsync(client, seeded.FirstVideoId, 85);
        Assert.Equal(HttpStatusCode.Forbidden, progressWithoutEnrollment.StatusCode);

        var courseProgressWithoutEnrollment = await client.GetAsync(
            $"/api/VideoProgress/course/{seeded.CourseId}");
        Assert.Equal(HttpStatusCode.NotFound, courseProgressWithoutEnrollment.StatusCode);

        var previewResponse = await client.GetAsync($"/api/Course/{seeded.CourseId}");
        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        using (var preview = JsonDocument.Parse(await previewResponse.Content.ReadAsStringAsync()))
        {
            var previewData = preview.RootElement.GetProperty("data");
            Assert.False(previewData.GetProperty("isEnrolled").GetBoolean());
            Assert.Equal(0, previewData.GetProperty("totalEnrolledStudents").GetInt32());
            Assert.All(
                previewData.GetProperty("videos").EnumerateArray(),
                video => Assert.Equal(string.Empty, video.GetProperty("videoUrl").GetString()));
        }

        var enrollmentResponse = await client.PostAsync($"/api/Enrollment/{seeded.CourseId}", null);
        Assert.Equal(HttpStatusCode.OK, enrollmentResponse.StatusCode);

        var duplicateEnrollmentResponse = await client.PostAsync($"/api/Enrollment/{seeded.CourseId}", null);
        Assert.Equal(HttpStatusCode.BadRequest, duplicateEnrollmentResponse.StatusCode);

        var missingVideoProgress = await client.GetAsync(
            $"/api/VideoProgress/video/{seeded.FirstVideoId}");
        Assert.Equal(HttpStatusCode.NotFound, missingVideoProgress.StatusCode);

        var courseResponse = await client.GetAsync($"/api/Course/{seeded.CourseId}");
        Assert.Equal(HttpStatusCode.OK, courseResponse.StatusCode);
        using (var course = JsonDocument.Parse(await courseResponse.Content.ReadAsStringAsync()))
        {
            var courseData = course.RootElement.GetProperty("data");
            Assert.True(courseData.GetProperty("isEnrolled").GetBoolean());
            Assert.Equal(1, courseData.GetProperty("totalEnrolledStudents").GetInt32());
            Assert.Equal(2, courseData.GetProperty("videos").GetArrayLength());
            Assert.All(
                courseData.GetProperty("videos").EnumerateArray(),
                video => Assert.False(string.IsNullOrWhiteSpace(video.GetProperty("videoUrl").GetString())));
        }

        var outOfOrderResponse = await UpdateProgressAsync(client, seeded.SecondVideoId, 85);
        Assert.Equal(HttpStatusCode.Forbidden, outOfOrderResponse.StatusCode);

        var lockedQuizResponse = await client.GetAsync($"/api/Quiz/{seeded.QuizId}");
        Assert.Equal(HttpStatusCode.Forbidden, lockedQuizResponse.StatusCode);

        var firstVideoResponse = await UpdateProgressAsync(client, seeded.FirstVideoId, 85);
        Assert.Equal(HttpStatusCode.OK, firstVideoResponse.StatusCode);

        var secondVideoResponse = await UpdateProgressAsync(client, seeded.SecondVideoId, 85);
        Assert.Equal(HttpStatusCode.OK, secondVideoResponse.StatusCode);

        var progressResponse = await client.GetAsync($"/api/VideoProgress/course/{seeded.CourseId}");
        Assert.Equal(HttpStatusCode.OK, progressResponse.StatusCode);
        using (var progress = JsonDocument.Parse(await progressResponse.Content.ReadAsStringAsync()))
        {
            Assert.Equal(100, progress.RootElement.GetProperty("overallProgress").GetSingle());
            Assert.True(progress.RootElement.GetProperty("isEligibleForQuiz").GetBoolean());
        }

        var eligibilityResponse = await client.GetAsync(
            $"/api/VideoProgress/check-eligibility/{seeded.CourseId}");
        Assert.Equal(HttpStatusCode.OK, eligibilityResponse.StatusCode);
        using (var eligibility = JsonDocument.Parse(
            await eligibilityResponse.Content.ReadAsStringAsync()))
        {
            Assert.True(eligibility.RootElement.GetProperty("isEligible").GetBoolean());
        }

        var quizResponse = await client.GetAsync($"/api/Quiz/{seeded.QuizId}");
        Assert.Equal(HttpStatusCode.OK, quizResponse.StatusCode);
        var answer = await ReadFirstQuizAnswerAsync(quizResponse);

        var submissionResponse = await client.PostAsJsonAsync("/api/Quiz/submit", new
        {
            quizId = seeded.QuizId,
            studentAnswers = new[]
            {
                new { questionId = answer.QuestionId, choiceId = answer.ChoiceId }
            }
        });
        Assert.Equal(HttpStatusCode.OK, submissionResponse.StatusCode);
        using (var submission = JsonDocument.Parse(await submissionResponse.Content.ReadAsStringAsync()))
        {
            Assert.Equal(100, submission.RootElement.GetProperty("data").GetProperty("score").GetInt32());
            Assert.True(submission.RootElement.GetProperty("data").GetProperty("isCompleted").GetBoolean());
        }

        var duplicateSubmissionResponse = await client.PostAsJsonAsync("/api/Quiz/submit", new
        {
            quizId = seeded.QuizId,
            studentAnswers = new[]
            {
                new { questionId = answer.QuestionId, choiceId = answer.ChoiceId }
            }
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateSubmissionResponse.StatusCode);

        var certificatesResponse = await client.GetAsync("/api/Certificate/user");
        Assert.Equal(HttpStatusCode.OK, certificatesResponse.StatusCode);
        using var certificates = JsonDocument.Parse(await certificatesResponse.Content.ReadAsStringAsync());
        var certificateItems = certificates.RootElement.GetProperty("data");
        Assert.Single(certificateItems.EnumerateArray());
        Assert.Equal(
            $"/api/Certificate/{certificateItems[0].GetProperty("id").GetInt32()}/file",
            certificateItems[0].GetProperty("pdfUrl").GetString());
    }

    [Fact]
    public async Task AFailedQuiz_DoesNotRevealTheRightAnswers()
    {
        var seeded = await SeedLearningJourneyAsync();
        using var client = CreateAuthenticatedClient();
        await client.PostAsync($"/api/Enrollment/{seeded.CourseId}", null);
        await UpdateProgressAsync(client, seeded.FirstVideoId, 85);
        await UpdateProgressAsync(client, seeded.SecondVideoId, 85);
        using var quiz = JsonDocument.Parse(
            await (await client.GetAsync($"/api/Quiz/{seeded.QuizId}")).Content.ReadAsStringAsync());
        var question = quiz.RootElement.GetProperty("data").GetProperty("questions")[0];

        var response = await client.PostAsJsonAsync("/api/Quiz/submit", new
        {
            quizId = seeded.QuizId,
            studentAnswers = new[]
            {
                new
                {
                    questionId = question.GetProperty("id").GetInt32(),
                    choiceId = question.GetProperty("choices")[1].GetProperty("id").GetInt32()
                }
            }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = result.RootElement.GetProperty("data");
        Assert.False(data.GetProperty("isCompleted").GetBoolean());
        Assert.Equal(
            JsonValueKind.Null,
            data.GetProperty("questionResults")[0].GetProperty("correctChoice").ValueKind);
    }

    [Fact]
    public async Task ARemovedLesson_DoesNotCountTowardsCompletion()
    {
        var seeded = await SeedLearningJourneyAsync();
        using var client = CreateAuthenticatedClient();
        await client.PostAsync($"/api/Enrollment/{seeded.CourseId}", null);
        await UpdateProgressAsync(client, seeded.FirstVideoId, 85);
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await dbContext.Videos.FindAsync(seeded.FirstVideoId))!.IsDeleted = true;
            await dbContext.SaveChangesAsync();
        }

        using var progress = JsonDocument.Parse(
            await (await client.GetAsync($"/api/VideoProgress/course/{seeded.CourseId}")).Content.ReadAsStringAsync());
        using var library = JsonDocument.Parse(
            await (await client.GetAsync("/api/Enrollment")).Content.ReadAsStringAsync());

        Assert.Equal(0, progress.RootElement.GetProperty("completedVideos").GetInt32());
        Assert.False(progress.RootElement.GetProperty("isEligibleForQuiz").GetBoolean());
        Assert.DoesNotContain("\"completedVideos\":1", library.RootElement.GetRawText());
    }

    [Fact]
    public async Task ALessonOnceCompleted_StaysCompletedWhenItsLengthIsCorrected()
    {
        var seeded = await SeedLearningJourneyAsync();
        using var client = CreateAuthenticatedClient();
        await client.PostAsync($"/api/Enrollment/{seeded.CourseId}", null);
        await UpdateProgressAsync(client, seeded.FirstVideoId, 90);
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await dbContext.Videos.FindAsync(seeded.FirstVideoId))!.VideoDuration = TimeSpan.FromSeconds(200);
            await dbContext.SaveChangesAsync();
        }

        var later = await UpdateProgressAsync(client, seeded.FirstVideoId, 95);
        var rewound = await UpdateProgressAsync(client, seeded.FirstVideoId, 10);

        using var laterBody = JsonDocument.Parse(await later.Content.ReadAsStringAsync());
        using var rewoundBody = JsonDocument.Parse(await rewound.Content.ReadAsStringAsync());
        Assert.True(laterBody.RootElement.GetProperty("data").GetProperty("isCompleted").GetBoolean());
        Assert.Equal(95, rewoundBody.RootElement.GetProperty("data").GetProperty("watchedDuration").GetDouble());
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _factory.GenerateToken("User"));
        return client;
    }

    private static Task<HttpResponseMessage> UpdateProgressAsync(
        HttpClient client,
        int videoId,
        int watchedSeconds)
    {
        return client.PostAsJsonAsync("/api/VideoProgress/update", new { videoId, watchedSeconds });
    }

    [Fact]
    public async Task PublishingACourseQuizAgain_ReplacesItsQuestionsAndKeepsEarnedResults()
    {
        using var client = CreateAuthenticatedClient();
        var seeded = await SeedLearningJourneyAsync();
        await client.PostAsync($"/api/Enrollment/{seeded.CourseId}", null);
        await UpdateProgressAsync(client, seeded.FirstVideoId, 85);
        await UpdateProgressAsync(client, seeded.SecondVideoId, 85);
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var earlierStudent = new AppUser { DisplayName = "طالب سابق", UserName = $"earlier-{seeded.QuizId}" };
            dbContext.AddRange(earlierStudent, new Certificate
            {
                Name = "شهادة سابقة", Description = "وصف", PdfUrl = "earlier.pdf", UserId = earlierStudent.Id, QuizId = seeded.QuizId
            });
            await dbContext.SaveChangesAsync();
        }

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var response = await scope.ServiceProvider.GetRequiredService<IQuizService>().PublishCourseQuizAsync(new CreateQuizDto
            {
                CourseId = seeded.CourseId,
                Name = "الاختبار العام في الزكاة",
                Description = "أسئلة عامة",
                Questions =
                [
                    new CreateQuestionDto
                    {
                        Text = "سؤال جديد",
                        CorrectChoiceIndex = 1,
                        Choices = [new CreateChoiceDto { Text = "خطأ" }, new CreateChoiceDto { Text = "صواب" }]
                    }
                ]
            });
            Assert.Equal(200, response.StatusCode);
        }

        using var quiz = JsonDocument.Parse(await (await client.GetAsync($"/api/Quiz/{seeded.QuizId}")).Content.ReadAsStringAsync());
        var data = quiz.RootElement.GetProperty("data");
        Assert.Equal("الاختبار العام في الزكاة", data.GetProperty("name").GetString());
        var question = Assert.Single(data.GetProperty("questions").EnumerateArray());
        Assert.Equal("سؤال جديد", question.GetProperty("text").GetString());
        var rightChoice = question.GetProperty("choices").EnumerateArray()
            .Single(choice => choice.GetProperty("text").GetString() == "صواب");

        var submission = await client.PostAsJsonAsync("/api/Quiz/submit", new
        {
            quizId = seeded.QuizId,
            studentAnswers = new[] { new { questionId = question.GetProperty("id").GetInt32(), choiceId = rightChoice.GetProperty("id").GetInt32() } }
        });
        using var result = JsonDocument.Parse(await submission.Content.ReadAsStringAsync());
        Assert.Equal(100, result.RootElement.GetProperty("data").GetProperty("score").GetInt32());

        await using var check = _factory.Services.CreateAsyncScope();
        Assert.True(await check.ServiceProvider.GetRequiredService<AppDbContext>().Set<Certificate>()
            .AnyAsync(certificate => certificate.Name == "شهادة سابقة" && certificate.QuizId == seeded.QuizId));
    }

    [Fact]
    public async Task RemovingACourseQuiz_HidesItAndKeepsWhatStudentsEarned()
    {
        using var client = CreateAuthenticatedClient();
        var seeded = await SeedLearningJourneyAsync();
        await client.PostAsync($"/api/Enrollment/{seeded.CourseId}", null);
        await UpdateProgressAsync(client, seeded.FirstVideoId, 85);
        await UpdateProgressAsync(client, seeded.SecondVideoId, 85);
        var answer = await ReadFirstQuizAnswerAsync(await client.GetAsync($"/api/Quiz/{seeded.QuizId}"));
        var submission = await client.PostAsJsonAsync("/api/Quiz/submit", new
        {
            quizId = seeded.QuizId,
            studentAnswers = new[] { new { questionId = answer.QuestionId, choiceId = answer.ChoiceId } }
        });
        Assert.Equal(HttpStatusCode.OK, submission.StatusCode);

        string[] earned = ["/api/Certificate/user", "/api/Achievements/mine", "/api/Rank/calculate"];
        var before = new List<string>();
        foreach (var page in earned)
            before.Add(await client.GetStringAsync(page));
        Assert.Contains("اختبار رحلة التعلم", JsonDocument.Parse(before[0]).RootElement.GetProperty("data")[0].GetProperty("quizName").GetString());

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await dbContext.Quizzes.SingleAsync(quiz => quiz.Id == seeded.QuizId)).IsDeleted = true;
            await dbContext.SaveChangesAsync();
        }

        for (var index = 0; index < earned.Length; index++)
            Assert.Equal(before[index], await client.GetStringAsync(earned[index]));

        using var certificates = JsonDocument.Parse(before[0]);
        var address = certificates.RootElement.GetProperty("data")[0].GetProperty("pdfUrl").GetString();
        // The tests issue certificates without a file, so this answer means the certificate itself was found.
        using var file = JsonDocument.Parse(await (await client.GetAsync(address)).Content.ReadAsStringAsync());
        Assert.Equal("ملف الشهادة غير موجود", file.RootElement.GetProperty("message").GetString());

        using var course = JsonDocument.Parse(await client.GetStringAsync($"/api/Course/{seeded.CourseId}"));
        Assert.Empty(course.RootElement.GetProperty("data").GetProperty("quizzes").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/Quiz/{seeded.QuizId}")).StatusCode);
    }

    private static async Task<QuizAnswer> ReadFirstQuizAnswerAsync(HttpResponseMessage response)
    {
        using var quiz = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var question = quiz.RootElement.GetProperty("data").GetProperty("questions")[0];
        return new QuizAnswer(
            question.GetProperty("id").GetInt32(),
            question.GetProperty("choices")[0].GetProperty("id").GetInt32());
    }

    private async Task<SeededLearningJourney> SeedLearningJourneyAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await userManager.FindByEmailAsync("user@test.com")
            ?? throw new InvalidOperationException("The integration-test user was not seeded.");

        var suffix = Guid.NewGuid().ToString("N");
        var course = new Course
        {
            Name = $"رحلة تعلم {suffix}",
            Description = "دورة اختبارية لرحلة التعلم الكاملة",
            Author = "Integration Tests",
            CourseLanguage = "العربية",
            CourseVideosCount = 2,
            ImageUrl = "https://example.test/learning-journey.jpg",
            rating = 5,
            Category = new Category
            {
                Name = $"فئة {suffix}",
                Description = "فئة اختبارية",
                ImageUrl = "https://example.test/category.jpg",
                Courses = []
            },
            Videos =
            [
                new Video
                {
                    Title = "الدرس الأول",
                    Description = "الدرس الأول",
                    VideoUrl = "https://youtu.be/integration001",
                    ThumbnailUrl = "https://example.test/video-1.jpg",
                    VideoDuration = TimeSpan.FromSeconds(100),
                    OrderInCourse = 1
                },
                new Video
                {
                    Title = "الدرس الثاني",
                    Description = "الدرس الثاني",
                    VideoUrl = "https://youtu.be/integration002",
                    ThumbnailUrl = "https://example.test/video-2.jpg",
                    VideoDuration = TimeSpan.FromSeconds(100),
                    OrderInCourse = 2
                }
            ],
            Quizzes =
            [
                new Quiz
                {
                    Name = "اختبار رحلة التعلم",
                    Description = "اختبار تكامل",
                    Questions =
                    [
                        new Question
                        {
                            Text = "ما الإجابة الصحيحة؟",
                            Choices =
                            [
                                new Choice { Text = "الإجابة الصحيحة" },
                                new Choice { Text = "إجابة أخرى" }
                            ]
                        }
                    ],
                    Progresses = [],
                    Certificates = []
                }
            ],
            enrollments = [],
            Review = []
        };

        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync();

        var question = course.Quizzes.Single().Questions.Single();
        question.CorrectChoiceId = question.Choices[0].Id;
        await dbContext.SaveChangesAsync();

        return new SeededLearningJourney(
            course.Id,
            course.Videos.Single(video => video.OrderInCourse == 1).Id,
            course.Videos.Single(video => video.OrderInCourse == 2).Id,
            course.Quizzes.Single().Id);
    }

    private sealed record SeededLearningJourney(
        int CourseId,
        int FirstVideoId,
        int SecondVideoId,
        int QuizId);

    private sealed record QuizAnswer(int QuestionId, int ChoiceId);
}
