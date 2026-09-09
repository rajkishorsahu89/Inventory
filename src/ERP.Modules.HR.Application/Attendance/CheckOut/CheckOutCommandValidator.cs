using FluentValidation;

namespace ERP.Modules.HR.Application.Attendance.CheckOut;

public class CheckOutCommandValidator : AbstractValidator<CheckOutCommand>
{
    public CheckOutCommandValidator()
    {
        RuleFor(x => x.AttendanceRecordId).NotEmpty();
    }
}
