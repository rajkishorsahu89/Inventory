using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public record CreateGoalCommand(string Title, string? Description, DateOnly? DueDate) : IRequest<Guid>;
