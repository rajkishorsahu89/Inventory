using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.UpdateBonus;

public record UpdateBonusCommand(Guid Id, decimal Amount, string Reason) : IRequest;
