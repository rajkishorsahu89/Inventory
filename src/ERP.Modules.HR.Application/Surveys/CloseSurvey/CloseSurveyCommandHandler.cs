using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Surveys;
using MediatR;

namespace ERP.Modules.HR.Application.Surveys.CloseSurvey;

public class CloseSurveyCommandHandler : IRequestHandler<CloseSurveyCommand>
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CloseSurveyCommandHandler(ISurveyRepository surveyRepository, IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CloseSurveyCommand request, CancellationToken cancellationToken)
    {
        var survey = await _surveyRepository.GetById(request.SurveyId, cancellationToken)
            ?? throw new DomainException("Survey not found.");

        survey.Close();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
