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
    private readonly ISurveyQuestionRepository _questionRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitSurveyResponseCommandHandler(
        ISurveyRepository surveyRepository,
        ISurveyResponseRepository responseRepository,
        ISurveyParticipantRepository participantRepository,
        ISurveyQuestionRepository questionRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _responseRepository = responseRepository;
        _participantRepository = participantRepository;
        _questionRepository = questionRepository;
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

        var hasMultiAnswers = request.Answers is { Count: > 0 };

        if (hasMultiAnswers)
        {
            // Multi-question: validate all answers refer to questions on this survey,
            // then persist one SurveyResponse per answer. Comment goes on the first row.
            var questions = await _questionRepository.GetBySurveyId(request.SurveyId, cancellationToken);
            var questionIds = questions.Select(q => q.Id).ToHashSet();

            for (var i = 0; i < request.Answers!.Count; i++)
            {
                var answer = request.Answers[i];
                if (!questionIds.Contains(answer.QuestionId))
                    throw new DomainException($"Question {answer.QuestionId} does not belong to this survey.");

                var response = SurveyResponse.Submit(
                    _tenantContext.TenantId, request.SurveyId, answer.Score,
                    i == 0 ? request.Comment : null, answer.QuestionId);
                await _responseRepository.Add(response, cancellationToken);
            }
        }
        else
        {
            // Legacy single-question path
            if (request.Score is null)
                throw new DomainException("Score is required.");

            var response = SurveyResponse.Submit(_tenantContext.TenantId, request.SurveyId, request.Score.Value, request.Comment);
            await _responseRepository.Add(response, cancellationToken);
        }

        var participant = SurveyParticipant.Record(_tenantContext.TenantId, request.SurveyId, request.EmployeeId);
        await _participantRepository.Add(participant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
