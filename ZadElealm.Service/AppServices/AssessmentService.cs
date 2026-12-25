using ZadElealm.Core.Enums;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Core.ServiceDto;
using ZadElealm.Core.Specifications.Assessment;
using ZadElealm.Service.Assessments;

namespace ZadElealm.Service.AppServices;

public sealed class AssessmentService : IAssessmentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEnrollmentReadRepository _enrollmentReadRepository;
    private readonly ICertificateService _certificateService;
    private readonly INotificationService _notificationService;
    private readonly ICertificateFileStorage _certificateFileStorage;

    public AssessmentService(
        IUnitOfWork unitOfWork,
        IEnrollmentReadRepository enrollmentReadRepository,
        ICertificateService certificateService,
        INotificationService notificationService,
        ICertificateFileStorage certificateFileStorage)
    {
        _unitOfWork = unitOfWork;
        _enrollmentReadRepository = enrollmentReadRepository;
        _certificateService = certificateService;
        _notificationService = notificationService;
        _certificateFileStorage = certificateFileStorage;
    }

    public async Task<ApiDataResponse> GetAvailableAssessmentsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new ApiDataResponse(400, null, "بيانات المستخدم غير صالحة");

        var assessments = await _unitOfWork.Repository<Assessment>()
            .GetAllWithSpecNoTrackingAsync(new ActiveAssessmentsSpecification(), cancellationToken);
        var progresses = await _unitOfWork.Repository<AssessmentProgress>()
            .GetAllWithSpecNoTrackingAsync(new AssessmentProgressSpecification(userId), cancellationToken);
        var eligibleCategoryIds = await GetEligibleCategoryIdsAsync(userId, cancellationToken);
        var progressByAssessment = progresses.ToDictionary(x => x.AssessmentId);

        var result = assessments.Select(assessment =>
        {
            progressByAssessment.TryGetValue(assessment.Id, out var progress);
            return new AssessmentSummaryDto
            {
                Id = assessment.Id,
                Name = assessment.Name,
                Description = assessment.Description,
                CategoryName = assessment.Category.Name,
                PassingScore = assessment.PassingScore,
                IsEligible = eligibleCategoryIds.Contains(assessment.CategoryId),
                IsCompleted = progress?.IsCompleted == true,
                BestScore = progress?.AttemptSubmittedAtUtc is null ? null : progress.Score
            };
        }).ToList();

        return new ApiDataResponse(200, result);
    }

    public async Task<ApiDataResponse> GetAssessmentAsync(string userId, int assessmentId)
    {
        var (assessment, error) = await LoadEligibleAssessmentAsync(userId, assessmentId);
        if (error != null)
            return error;

        var progress = await GetProgressAsync(userId, assessmentId);
        if (progress?.IsCompleted == true)
            return new ApiDataResponse(409, null, "تم اجتياز الاختبار مسبقًا");

        var form = AssessmentFormSelector.Select(assessment!, userId, progress?.AssessmentFormId);
        if (form == null)
            return new ApiDataResponse(409, null, "لا يوجد نموذج متاح للاختبار حاليًا");

        progress = await OpenAttemptAsync(progress, assessment!, form, userId);

        return new ApiDataResponse(200, BuildStudentView(assessment!, form, progress));
    }

    public async Task<ApiDataResponse> SubmitAssessmentAsync(
        string userId,
        int assessmentId,
        AssessmentSubmissionDto submission)
    {
        if (submission?.StudentAnswers == null)
            return new ApiDataResponse(400, null, "إجابات الاختبار مطلوبة");

        var (assessment, error) = await LoadEligibleAssessmentAsync(userId, assessmentId);
        if (error != null)
            return error;

        var existingProgress = await GetProgressAsync(userId, assessmentId);
        var attemptError = AssessmentAttemptRules.ValidateSubmission(existingProgress, DateTime.UtcNow);
        if (attemptError != null)
            return attemptError;

        var form = AssessmentFormSelector.Select(assessment!, userId, existingProgress!.AssessmentFormId);
        if (form == null)
            return new ApiDataResponse(409, null, "لا يوجد نموذج متاح للاختبار حاليًا");

        var validationError = AssessmentGrader.ValidateAnswers(form, submission.StudentAnswers);
        if (validationError != null)
            return validationError;

        var grade = AssessmentGrader.Grade(
            form,
            submission.StudentAnswers,
            assessment!.PassingScore);

        await _unitOfWork.BeginTransactionAsync();
        string? generatedCertificateFile = null;
        try
        {
            await SaveSubmissionAsync(existingProgress, form.Id, grade);

            if (grade.IsCompleted)
            {
                var artifacts = await CreateCompletionArtifactsAsync(
                    userId,
                    assessmentId,
                    assessment.Name);
                generatedCertificateFile = artifacts.CertificateFileName;
                if (artifacts.Error != null)
                {
                    _certificateFileStorage.DeletePrivateFileIfExists(generatedCertificateFile);
                    return await RollbackAsync(artifacts.Error);
                }
            }

            await _unitOfWork.CommitTransactionAsync();
            return BuildSubmissionResponse(assessment.Name, existingProgress, grade);
        }
        catch
        {
            _certificateFileStorage.DeletePrivateFileIfExists(generatedCertificateFile);
            await _unitOfWork.RollbackTransactionAsync();
            return new ApiDataResponse(500, null, "حدث خطأ أثناء حفظ نتيجة الاختبار");
        }
    }

    // Resumes the open attempt, or starts one when there is none or the last one is over.
    private async Task<AssessmentProgress> OpenAttemptAsync(
        AssessmentProgress? progress,
        Assessment assessment,
        AssessmentForm form,
        string userId)
    {
        var now = DateTime.UtcNow;
        if (progress == null)
        {
            progress = new AssessmentProgress
            {
                AppUserId = userId,
                AssessmentId = assessment.Id,
                AssessmentFormId = form.Id,
                Score = 0,
                AttemptStartedAtUtc = now,
                AttemptExpiresAtUtc = now.AddMinutes(assessment.DurationMinutes),
                CreatedAt = now
            };
            await _unitOfWork.Repository<AssessmentProgress>().AddAsync(progress);
            await _unitOfWork.Complete();
        }
        else if (AssessmentAttemptRules.NeedsRestart(progress, now))
        {
            progress.AssessmentFormId = form.Id;
            progress.AttemptStartedAtUtc = now;
            progress.AttemptExpiresAtUtc = now.AddMinutes(assessment.DurationMinutes);
            progress.AttemptSubmittedAtUtc = null;
            _unitOfWork.Repository<AssessmentProgress>().Update(progress);
            await _unitOfWork.Complete();
        }

        return progress;
    }

    private static AssessmentDto BuildStudentView(
        Assessment assessment,
        AssessmentForm form,
        AssessmentProgress progress)
        => new()
        {
            Id = assessment.Id,
            Name = assessment.Name,
            Description = assessment.Description,
            PassingScore = assessment.PassingScore,
            DurationMinutes = assessment.DurationMinutes,
            // The database returns times without saying they are UTC; the student's timer needs to know.
            AttemptStartedAtUtc = DateTime.SpecifyKind(progress.AttemptStartedAtUtc!.Value, DateTimeKind.Utc),
            AttemptExpiresAtUtc = DateTime.SpecifyKind(progress.AttemptExpiresAtUtc!.Value, DateTimeKind.Utc),
            Questions = form.Questions
                .OrderBy(question => question.DisplayOrder)
                .Select(question => new AssessmentQuestionDto
                {
                    Id = question.Id,
                    Text = question.Text,
                    Choices = question.Choices
                        .OrderBy(choice => choice.Id)
                        .Select(choice => new AssessmentChoiceDto
                        {
                            Id = choice.Id,
                            Text = choice.Text
                        }).ToList()
                }).ToList()
        };

    private async Task SaveSubmissionAsync(
        AssessmentProgress progress,
        int formId,
        AssessmentGrade grade)
    {
        progress.AssessmentFormId = formId;
        progress.Score = Math.Max(progress.Score, grade.Score);
        progress.IsCompleted = progress.IsCompleted || grade.IsCompleted;
        progress.AttemptSubmittedAtUtc = DateTime.UtcNow;
        _unitOfWork.Repository<AssessmentProgress>().Update(progress);
        await _unitOfWork.Complete();
    }

    private async Task<CompletionArtifactsResult> CreateCompletionArtifactsAsync(
        string userId,
        int assessmentId,
        string assessmentName)
    {
        var certificateResult = await _certificateService
            .GenerateAndSaveAssessmentCertificate(userId, assessmentId);
        if (certificateResult.StatusCode != 200 ||
            certificateResult.Data is not Certificate certificate)
        {
            return new CompletionArtifactsResult(
                new ApiDataResponse(500, null, "تعذر إنشاء شهادة الاختبار"),
                null);
        }

        try
        {
            await _unitOfWork.Repository<Certificate>().AddAsync(certificate);
            await _unitOfWork.Complete();

            var notificationResult = await _notificationService.SendNotificationAsync(
                BuildCertificateNotification(userId, assessmentName));
            var error = notificationResult.StatusCode == 200
                ? null
                : new ApiDataResponse(500, null, "تعذر إنشاء إشعار الشهادة");
            return new CompletionArtifactsResult(error, certificate.PdfUrl);
        }
        catch
        {
            _certificateFileStorage.DeletePrivateFileIfExists(certificate.PdfUrl);
            throw;
        }
    }

    private static NotificationServiceDto BuildCertificateNotification(
        string userId,
        string assessmentName)
        => new()
        {
            Title = "مبارك على اجتيازك!",
            Description = $"لقد اجتزت {assessmentName} بنجاح، وأصبحت شهادتك متاحة في قسم الشهادات.",
            Type = NotificationType.Certificate,
            UserId = userId
        };

    private async Task<ApiDataResponse> RollbackAsync(ApiDataResponse response)
    {
        await _unitOfWork.RollbackTransactionAsync();
        return response;
    }

    private static ApiDataResponse BuildSubmissionResponse(
        string assessmentName,
        AssessmentProgress progress,
        AssessmentGrade grade)
        => new(200, new AssessmentResultDto
        {
            AssessmentName = assessmentName,
            Score = grade.Score,
            IsCompleted = grade.IsCompleted,
            TotalQuestions = grade.TotalQuestions,
            CorrectAnswers = grade.CorrectAnswers,
            Date = progress.AttemptSubmittedAtUtc!.Value
        }, grade.IsCompleted
            ? "تهانينا! لقد اجتزت الاختبار بنجاح"
            : "تم تسليم الاختبار");

    private async Task<(Assessment? Assessment, ApiDataResponse? Error)> LoadEligibleAssessmentAsync(
        string userId,
        int assessmentId)
    {
        if (string.IsNullOrWhiteSpace(userId) || assessmentId <= 0)
            return (null, new ApiDataResponse(400, null, "بيانات الاختبار غير صالحة"));

        var assessment = await _unitOfWork.Repository<Assessment>()
            .GetEntityWithSpecNoTrackingAsync(new AssessmentWithFormsSpecification(assessmentId));
        if (assessment == null)
            return (null, new ApiDataResponse(404, null, "الاختبار غير موجود"));

        var eligibleCategoryIds = await GetEligibleCategoryIdsAsync(userId);
        return !eligibleCategoryIds.Contains(assessment.CategoryId)
            ? (null, new ApiDataResponse(403, null, "أكمل جميع دروس دورة واحدة في هذا التصنيف لفتح الاختبار"))
            : (assessment, null);
    }

    private async Task<HashSet<int>> GetEligibleCategoryIdsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var categoryIds = await _enrollmentReadRepository
            .GetCompletedCourseCategoryIdsAsync(userId, cancellationToken);
        return categoryIds.ToHashSet();
    }

    private async Task<AssessmentProgress?> GetProgressAsync(string userId, int assessmentId)
        => await _unitOfWork.Repository<AssessmentProgress>()
            .GetEntityWithSpecAsync(new AssessmentProgressSpecification(userId, assessmentId));

    private sealed record CompletionArtifactsResult(
        ApiDataResponse? Error,
        string? CertificateFileName);
}
