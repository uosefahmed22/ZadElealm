using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Core.Specifications;
using ZadElealm.Core.Specifications.Quiz;
using ZadElealm.Core.Enums;
using ZadElealm.Core.ServiceDto;
using ZadElealm.Core.Errors;
using ZadElealm.Service.Quizzes;

namespace ZadElealm.Service.AppServices
{
    public class QuizService : IQuizService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICertificateService _certificateService;
        private readonly IVideoProgressService _videoProgressService;
        private readonly INotificationService _notificationService;
        private readonly ICertificateFileStorage _certificateFileStorage;

        public QuizService(IUnitOfWork unitOfWork,
            ICertificateService certificateService,
            IVideoProgressService videoProgressService,
            INotificationService notificationService,
            ICertificateFileStorage certificateFileStorage)
        {
            _unitOfWork = unitOfWork;
            _certificateService = certificateService;
            _videoProgressService = videoProgressService;
            _notificationService = notificationService;
            _certificateFileStorage = certificateFileStorage;
        }

        public async Task<ApiResponse> CreateQuizAsync(CreateQuizDto quizDto)
        {
            var validationError = QuizDraft.Validate(quizDto);
            if (validationError != null)
                return validationError;

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                await PersistQuizAsync(quizDto);
                await _unitOfWork.CommitTransactionAsync();
                return new ApiResponse(200, "تم إنشاء الاختبار بنجاح");
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                return new ApiResponse(500, "حدث خطأ أثناء إنشاء الاختبار");
            }
        }

        public async Task<ApiResponse> PublishCourseQuizAsync(CreateQuizDto quizDto)
        {
            var validationError = QuizDraft.Validate(quizDto);
            if (validationError != null)
                return validationError;

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                var published = await _unitOfWork.Repository<Quiz>()
                    .GetEntityWithSpecAsync(new PublishedCourseQuizSpecification(quizDto.CourseId));
                if (published == null)
                    await PersistQuizAsync(quizDto);
                else
                    await ReplaceQuestionsAsync(published, quizDto);

                await _unitOfWork.CommitTransactionAsync();
                return new ApiResponse(200, "تم نشر الاختبار للطلاب");
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                return new ApiResponse(500, "حدث خطأ أثناء نشر الاختبار");
            }
        }

        public async Task<ApiDataResponse> SubmitQuizAsync(string userId, QuizSubmissionDto submission)
        {
            var validationError = QuizGrader.ValidateSubmission(userId, submission);
            if (validationError != null)
                return validationError;

            var (context, preparationError) = await PrepareSubmissionAsync(userId, submission);
            if (preparationError != null)
                return preparationError;

            await _unitOfWork.BeginTransactionAsync();
            string? generatedCertificateFile = null;
            try
            {
                var progress = await SaveProgressAsync(
                    userId,
                    submission.QuizId,
                    context!.ExistingProgress,
                    context.Grade);

                if (context.Grade.IsCompleted)
                {
                    var completion = await CreateCompletionArtifactsAsync(userId, submission.QuizId);
                    generatedCertificateFile = completion.CertificateFileName;
                    if (completion.Error != null)
                    {
                        _certificateFileStorage.DeletePrivateFileIfExists(generatedCertificateFile);
                        await _unitOfWork.RollbackTransactionAsync();
                        return completion.Error;
                    }
                }

                await _unitOfWork.CommitTransactionAsync();
                return BuildSubmissionResponse(context.Quiz, progress, context.Grade);
            }
            catch
            {
                _certificateFileStorage.DeletePrivateFileIfExists(generatedCertificateFile);
                await _unitOfWork.RollbackTransactionAsync();
                return new ApiDataResponse(500, null, "حدث خطأ أثناء حفظ النتائج");
            }
        }

        private async Task PersistQuizAsync(CreateQuizDto quizDto)
        {
            var quiz = QuizDraft.Build(quizDto);

            await _unitOfWork.Repository<Quiz>().AddAsync(quiz);
            await _unitOfWork.Complete();

            QuizDraft.SetCorrectChoices(quiz, quizDto.Questions);
            await _unitOfWork.Complete();
        }

        private async Task ReplaceQuestionsAsync(Quiz published, CreateQuizDto quizDto)
        {
            foreach (var question in published.Questions)
                question.IsDeleted = true;

            var replacement = QuizDraft.Build(quizDto);
            published.Name = replacement.Name;
            published.Description = replacement.Description;
            published.Questions.AddRange(replacement.Questions);
            await _unitOfWork.Complete();

            QuizDraft.SetCorrectChoices(replacement, quizDto.Questions);
            await _unitOfWork.Complete();
        }

        private async Task<(SubmissionContext? Context, ApiDataResponse? Error)> PrepareSubmissionAsync(
            string userId,
            QuizSubmissionDto submission)
        {
            var quiz = await GetQuizAsync(submission.QuizId);
            var answersError = QuizGrader.ValidateAnswers(quiz, submission.StudentAnswers);
            if (answersError != null)
                return (null, answersError);

            var existingProgress = await GetProgressAsync(submission.QuizId, userId);
            if (existingProgress?.IsCompleted == true)
                return (null, new ApiDataResponse(400, null, "تم إكمال الاختبار مسبقاً"));

            var isEligible = await _videoProgressService
                .CheckCourseCompletionEligibilityAsync(userId, quiz!.CourseId);
            if (!isEligible)
                return (null, new ApiDataResponse(403, null,
                    "الرجاء إكمال جميع دروس الدورة للدخول للاختبار"));

            var grade = QuizGrader.Grade(quiz, submission.StudentAnswers);
            return (new SubmissionContext(quiz, existingProgress, grade), null);
        }

        private async Task<Quiz?> GetQuizAsync(int quizId)
        {
            var specification = new QuizWithQuestionsAndChoicesSpecification(quizId);
            return await _unitOfWork.Repository<Quiz>()
                .GetEntityWithSpecNoTrackingAsync(specification);
        }

        private async Task<Progress?> GetProgressAsync(int quizId, string userId)
        {
            var specification = new ProgressByQuizAndUserSpecification(quizId, userId);
            return await _unitOfWork.Repository<Progress>().GetEntityWithSpecAsync(specification);
        }

        private async Task<Progress> SaveProgressAsync(
            string userId,
            int quizId,
            Progress? existingProgress,
            QuizGrade grade)
        {
            var progress = existingProgress ?? new Progress
            {
                QuizId = quizId,
                AppUserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            progress.Score = Math.Max(progress.Score, grade.Score);
            progress.IsCompleted = progress.IsCompleted || grade.IsCompleted;

            if (existingProgress == null)
                await _unitOfWork.Repository<Progress>().AddAsync(progress);
            else
                _unitOfWork.Repository<Progress>().Update(progress);

            await _unitOfWork.Complete();
            return progress;
        }

        private async Task<CompletionArtifactsResult> CreateCompletionArtifactsAsync(
            string userId,
            int quizId)
        {
            var certificateResult = await _certificateService.GenerateAndSaveCertificate(userId, quizId);
            if (certificateResult.StatusCode != 200 || certificateResult.Data is not Certificate certificate)
                return new CompletionArtifactsResult(
                    new ApiDataResponse(500, null, "حدث خطأ أثناء إنشاء الشهادة"),
                    null);

            try
            {
                var notificationResult = await _notificationService.SendNotificationAsync(
                    BuildCertificateNotification(userId));
                if (notificationResult.StatusCode != 200)
                {
                    return new CompletionArtifactsResult(
                        new ApiDataResponse(500, null, "حدث خطأ أثناء إنشاء الإشعار"),
                        certificate.PdfUrl);
                }

                await _unitOfWork.Repository<Certificate>().AddAsync(certificate);
                await _unitOfWork.Complete();
                return new CompletionArtifactsResult(null, certificate.PdfUrl);
            }
            catch
            {
                _certificateFileStorage.DeletePrivateFileIfExists(certificate.PdfUrl);
                throw;
            }
        }

        private static NotificationServiceDto BuildCertificateNotification(string userId)
            => new()
            {
                Title = "مبارك على اجتيازك!",
                Description = "الحمد لله، لقد اجتزت الامتحان بنجاح! نسأل الله أن يبارك لك في علمك وعملك، وأن يجعلك من النافعين لدينك وأمتك. يمكنك الآن استلام شهادتك من قسم الشهادات. نسأل الله لك التوفيق والسداد في مسيرتك العلمية.",
                Type = NotificationType.Certificate,
                UserId = userId
            };

        private static ApiDataResponse BuildSubmissionResponse(
            Quiz quiz,
            Progress progress,
            QuizGrade grade)
        {
            var result = new QuizResultDto
            {
                QuizName = quiz.Name,
                Score = grade.Score,
                IsCompleted = grade.IsCompleted,
                TotalQuestions = grade.TotalQuestions,
                CorrectAnswers = grade.CorrectAnswers,
                UnansweredQuestions = grade.UnansweredQuestions,
                Date = progress.CreatedAt,
                QuestionResults = grade.QuestionResults
            };

            var message = grade.IsCompleted
                ? "تهانينا! لقد اجتزت الاختبار بنجاح"
                : "تم تسليم الاختبار";

            return new ApiDataResponse(200, result, message);
        }

        private sealed record SubmissionContext(
            Quiz Quiz,
            Progress? ExistingProgress,
            QuizGrade Grade);

        private sealed record CompletionArtifactsResult(
            ApiDataResponse? Error,
            string? CertificateFileName);
    }
}
