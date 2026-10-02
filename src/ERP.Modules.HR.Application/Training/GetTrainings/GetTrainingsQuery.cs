using MediatR;

namespace ERP.Modules.HR.Application.Training.GetTrainings;

public record GetTrainingsQuery : IRequest<IReadOnlyList<TrainingDto>>;
