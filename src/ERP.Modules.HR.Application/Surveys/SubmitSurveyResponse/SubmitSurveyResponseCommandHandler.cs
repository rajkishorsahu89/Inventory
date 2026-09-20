using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Surveys;
using MediatR;

namespace ERP.Modules.HR.Application.Surveys.SubmitSurveyResponse;

// SurveyParticipant (who responded) and SurveyResponse (what they said) are
// added in the same handler but never reference each other — this is the one
// place EmployeeId and an answer are both in scope at once, and neither entity
// carries a link to the other afterward. See SurveyResponse/SurveyParticipant.
public class SubmitSurveyResponseCommandHandler : IRequestHandler<SubmitSurveyResponseCommand>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly ISurveyResponseRepository _responseRepository;
    private readonly ISurveyParticipantRepository _participantRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitSurveyResponseCommandHandler(
        ISurveyRepository surveyRepository,
        ISurveyResponseRepository responseRepository,
        ISurveyParticipantRepository participantRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _responseRepository = responseRepository;
        _participantRepository = participantRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SubmitSurveyResponseCommand request, CancellationToken cancellationToken)
    {
        var survey = await _surveyRepository.GetById(request.SurveyId, cancellationToken)
            ?? throw new DomainException("Survey not found.");

        if (survey.Status != SurveyStatus.Published)
            throw new DomainException("This survey is not currently accepting responses.");

        if (await _participantRepository.HasResponded(request.SurveyId, request.EmployeeId, cancellationToken))
            throw new DomainException("You have already responded to this survey.");

        var response = SurveyResponse.Submit(_tenantContext.TenantId, request.SurveyId, request.Score, request.Comment);
        var participant = SurveyParticipant.Record(_tenantContext.TenantId, request.SurveyId, request.EmployeeId);

        await _responseRepository.Add(response, cancellationToken);
        await _participantRepository.Add(participant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
