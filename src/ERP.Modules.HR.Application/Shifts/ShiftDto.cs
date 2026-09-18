namespace ERP.Modules.HR.Application.Shifts;

public record ShiftDto(Guid Id, string Name, TimeOnly StartTime, TimeOnly EndTime, int GraceMinutes);
