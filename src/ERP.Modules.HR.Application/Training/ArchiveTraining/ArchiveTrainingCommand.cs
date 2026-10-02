using MediatR;

namespace ERP.Modules.HR.Application.Training.ArchiveTraining;

public record ArchiveTrainingCommand(Guid TrainingId) : IRequest;
