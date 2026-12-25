using ZadElealm.Core.Errors;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Apis.Commands.AssessmentCommands;

public sealed class SubmitAssessmentCommand : BaseCommand<ApiResponse>
{
    public string UserId { get; }
    public int AssessmentId { get; }
    public AssessmentSubmissionDto Submission { get; }

    public SubmitAssessmentCommand(string userId, int assessmentId, AssessmentSubmissionDto submission)
    {
        UserId = userId;
        AssessmentId = assessmentId;
        Submission = submission;
    }
}
