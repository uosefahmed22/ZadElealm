using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Commands.AssessmentCommands;

/// <summary>Opens the student's attempt, which starts its timer, or returns the one already open.</summary>
public sealed class StartAssessmentCommand : BaseCommand<ApiResponse>
{
    public string UserId { get; }
    public int AssessmentId { get; }

    public StartAssessmentCommand(string userId, int assessmentId)
    {
        UserId = userId;
        AssessmentId = assessmentId;
    }
}
