using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public record GetMyGoalsQuery : IRequest<IReadOnlyList<GoalDto>>;
