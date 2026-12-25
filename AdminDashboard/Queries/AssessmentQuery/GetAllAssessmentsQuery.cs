using AdminDashboard.Models;
using MediatR;

namespace AdminDashboard.Queries.AssessmentQuery;

public sealed class GetAllAssessmentsQuery : IRequest<AssessmentDashboardIndexViewModel>
{
}
