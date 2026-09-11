using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public record GetTeamGoalsQuery : IRequest<IReadOnlyList<GoalDto>>;
