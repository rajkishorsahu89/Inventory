namespace ERP.Modules.Payroll.Application.Bonuses;

public record BonusDto(
    Guid Id,
    Guid EmployeeId,
    decimal Amount,
    string Reason,
    Guid GrantedBy,
    DateTime GrantedAt,
    string Status);
