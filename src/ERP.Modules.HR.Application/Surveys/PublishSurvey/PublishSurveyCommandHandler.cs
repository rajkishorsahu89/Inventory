using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Surveys;
using MediatR;

namespace ERP.Modules.HR.Application.Surveys.PublishSurvey;

public class PublishSurveyCommandHandler : IRequestHandler<PublishSurveyCommand>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PublishSurveyCommandHandler(ISurveyRepository surveyRepository, IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(PublishSurveyCommand request, CancellationToken cancellationToken)
    {
        var survey = await _surveyRepository.GetById(request.SurveyId, cancellationToken)
            ?? throw new DomainException("Survey not found.");

        survey.Publish();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
