namespace ERP.Modules.HR.Application.Leave;

public record LeavePolicyDto(Guid Id, string Code, string Name, int AnnualDays, int CarryForwardLimit, bool IsActive);
