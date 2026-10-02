using MediatR;

namespace ERP.Modules.HR.Application.Training.GetTrainings;

public class GetTrainingsQueryHandler : IRequestHandler<GetTrainingsQuery, IReadOnlyList<TrainingDto>>
{
    private readonly ITrainingReadService _readService;

    public GetTrainingsQueryHandler(ITrainingReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<TrainingDto>> Handle(GetTrainingsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
