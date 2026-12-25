using MediatR;

namespace AdminDashboard.Commands.AssessmentCommand;

/// <summary>Returns the new active state, or null when the assessment does not exist.</summary>
public sealed class ToggleAssessmentCommand : IRequest<bool?>
{
    public int Id { get; init; }
}
