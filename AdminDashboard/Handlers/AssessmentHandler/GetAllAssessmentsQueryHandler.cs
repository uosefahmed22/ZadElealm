using AdminDashboard.Mappers;
using AdminDashboard.Models;
using AdminDashboard.Queries.AssessmentQuery;
using MediatR;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Assessment;

namespace AdminDashboard.Handlers.AssessmentHandler;

public sealed class GetAllAssessmentsQueryHandler
    : IRequestHandler<GetAllAssessmentsQuery, AssessmentDashboardIndexViewModel>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllAssessmentsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<AssessmentDashboardIndexViewModel> Handle(
        GetAllAssessmentsQuery request,
        CancellationToken cancellationToken)
    {
        var assessments = await _unitOfWork.Repository<Assessment>()
            .GetAllWithSpecNoTrackingAsync(new AssessmentDashboardSpecification(), cancellationToken);

        return new AssessmentDashboardIndexViewModel
        {
            Assessments = assessments.Select(assessment => assessment.ToListItem()).ToList()
        };
    }
}
