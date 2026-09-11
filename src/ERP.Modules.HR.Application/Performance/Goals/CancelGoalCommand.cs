using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public record CancelGoalCommand(Guid GoalId) : IRequest;
