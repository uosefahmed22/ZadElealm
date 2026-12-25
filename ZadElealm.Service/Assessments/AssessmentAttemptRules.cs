using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;

namespace ZadElealm.Service.Assessments;

// When a timed attempt may be submitted, and when opening the assessment has to start a new one.
internal static class AssessmentAttemptRules
{
    private static readonly TimeSpan SubmissionGracePeriod = TimeSpan.FromSeconds(30);

    public static bool NeedsRestart(AssessmentProgress progress, DateTime nowUtc)
        => progress.AttemptStartedAtUtc == null ||
           progress.AttemptExpiresAtUtc == null ||
           progress.AttemptSubmittedAtUtc != null ||
           progress.AttemptExpiresAtUtc <= nowUtc;

    public static ApiDataResponse? ValidateSubmission(
        AssessmentProgress? progress,
        DateTime nowUtc)
    {
        if (progress?.IsCompleted == true)
            return new ApiDataResponse(409, null, "تم اجتياز الاختبار مسبقًا");
        if (progress?.AttemptStartedAtUtc == null || progress.AttemptExpiresAtUtc == null)
            return new ApiDataResponse(409, null, "ابدأ الاختبار أولًا قبل إرسال الإجابات");
        if (progress.AttemptSubmittedAtUtc != null)
            return new ApiDataResponse(409, null, "تم تسليم هذه المحاولة بالفعل");
        if (nowUtc > progress.AttemptExpiresAtUtc.Value.Add(SubmissionGracePeriod))
            return new ApiDataResponse(409, null, "انتهى وقت المحاولة. افتح الاختبار لبدء محاولة جديدة");

        return null;
    }
}
