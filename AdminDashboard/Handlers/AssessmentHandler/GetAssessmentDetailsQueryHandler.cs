using AdminDashboard.Mappers;
using AdminDashboard.Models;
using AdminDashboard.Queries.AssessmentQuery;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Assessment;

namespace AdminDashboard.Handlers.AssessmentHandler;

public sealed class GetAssessmentDetailsQueryHandler
    : IRequestHandler<GetAssessmentDetailsQuery, AssessmentDashboardDetailsViewModel?>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAssessmentDetailsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<AssessmentDashboardDetailsViewModel?> Handle(
        GetAssessmentDetailsQuery request,
        CancellationToken cancellationToken)
    {
        // Admins also review inactive assessments, so the active-only filter is off.
        var assessment = await _unitOfWork.Repository<Assessment>()
            .GetEntityWithSpecNoTrackingAsync(
                new AssessmentWithFormsSpecification(request.Id, activeOnly: false),
                cancellationToken);

        return assessment?.ToDetails();
    }
}
