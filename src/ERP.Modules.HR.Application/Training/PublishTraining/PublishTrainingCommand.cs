using MediatR;

namespace ERP.Modules.HR.Application.Training.PublishTraining;

public record PublishTrainingCommand(Guid TrainingId) : IRequest;
