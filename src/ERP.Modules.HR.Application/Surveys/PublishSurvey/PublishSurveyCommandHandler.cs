using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Surveys;
using MediatR;

namespace ERP.Modules.HR.Application.Surveys.PublishSurvey;

public class PublishSurveyCommandHandler : IRequestHandler<PublishSurveyCommand>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PublishSurveyCommandHandler(ISurveyRepository surveyRepository, IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(PublishSurveyCommand request, CancellationToken cancellationToken)
    {
        var survey = await _surveyRepository.GetById(request.SurveyId, cancellationToken)
            ?? throw new DomainException("Survey not found.");

        var recipientUserIds = await _employeeRepository.GetLinkedUserIdsForAudience(survey.DepartmentId, survey.BranchId, cancellationToken);
        survey.Publish(recipientUserIds);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
