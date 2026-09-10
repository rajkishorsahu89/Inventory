using FluentValidation;

namespace ERP.Modules.HR.Application.Attendance.RegularizeAttendance;

public class RegularizeAttendanceCommandValidator : AbstractValidator<RegularizeAttendanceCommand>
{
    public RegularizeAttendanceCommandValidator()
    {
        RuleFor(x => x.AttendanceRecordId).NotEmpty();
        RuleFor(x => x.CheckInAt).NotEmpty();
    }
}
