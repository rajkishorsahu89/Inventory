using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.GrantBonus;

public record GrantBonusCommand(Guid EmployeeId, decimal Amount, string Reason) : IRequest<Guid>;
