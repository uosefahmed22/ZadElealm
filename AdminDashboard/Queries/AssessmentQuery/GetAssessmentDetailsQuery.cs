using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.AssessmentQuery;

/// <summary>Returns null when the assessment does not exist.</summary>
public sealed class GetAssessmentDetailsQuery : IRequest<AssessmentDashboardDetailsViewModel?>
{
    public int Id { get; init; }
}
