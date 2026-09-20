using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Surveys;
using MediatR;

namespace ERP.Modules.HR.Application.Surveys.CreateSurvey;

public class CreateSurveyCommandHandler : IRequestHandler<CreateSurveyCommand, Guid>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateSurveyCommandHandler(
        ISurveyRepository surveyRepository, ITenantContext tenantContext, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateSurveyCommand request, CancellationToken cancellationToken)
    {
        var survey = Survey.Create(_tenantContext.TenantId, request.Title, request.Description, _currentUserContext.UserId);

        await _surveyRepository.Add(survey, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return survey.Id;
    }
}
