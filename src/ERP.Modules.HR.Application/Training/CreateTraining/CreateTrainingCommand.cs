using MediatR;

namespace ERP.Modules.HR.Application.Training.CreateTraining;

public record CreateTrainingCommand(
    string Title,
    string? Description,
    string? Category,
    int? DurationHours,
    DateOnly? ScheduledDate) : IRequest<Guid>;
