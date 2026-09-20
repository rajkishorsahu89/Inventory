namespace ERP.Modules.Payroll.Application.SalaryRevisions;

public record SalaryRevisionRequestDto(
    Guid Id,
    Guid EmployeeId,
    Guid RequestedByUserId,
    decimal CurrentBasic,
    decimal CurrentHra,
    decimal CurrentSpecialAllowance,
    decimal CurrentGross,
    decimal ProposedBasic,
    decimal ProposedHra,
    decimal ProposedSpecialAllowance,
    decimal ProposedGross,
    DateOnly EffectiveFrom,
    string Reason,
    string Status,
    DateTimeOffset RequestedAt,
    Guid? DecidedBy,
    DateTimeOffset? DecidedAt,
    string? RejectionReason);
