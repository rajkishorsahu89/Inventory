using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.GetBonusesForEmployee;

public record GetBonusesForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<BonusDto>>;
