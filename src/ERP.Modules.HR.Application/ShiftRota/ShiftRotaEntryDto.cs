namespace ERP.Modules.HR.Application.ShiftRota;

public record ShiftRotaEntryDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    Guid ShiftId,
    string ShiftName,
    string ShiftStartTime,
    string ShiftEndTime,
    DateOnly Date);
