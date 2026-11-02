using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.CancelBonus;

public record CancelBonusCommand(Guid Id) : IRequest;
