using FluentValidation;

namespace ERP.Modules.HR.Application.Attendance.CreateManualAttendance;

public class CreateManualAttendanceCommandValidator : AbstractValidator<CreateManualAttendanceCommand>
{
    public CreateManualAttendanceCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Date).NotEmpty();
        RuleFor(x => x.CheckInAt).NotEmpty();
    }
}
