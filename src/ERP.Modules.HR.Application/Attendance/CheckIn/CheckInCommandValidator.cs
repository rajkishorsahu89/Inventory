using FluentValidation;

namespace ERP.Modules.HR.Application.Attendance.CheckIn;

public class CheckInCommandValidator : AbstractValidator<CheckInCommand>
{
    public CheckInCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Source).IsInEnum();
    }
}
