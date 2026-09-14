using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.GetBonuses;

public record GetBonusesQuery : IRequest<IReadOnlyList<BonusDto>>;
