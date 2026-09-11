using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public record UpdateGoalProgressCommand(Guid GoalId, int ProgressPercent) : IRequest;
