using FluentValidation;

namespace ERP.Modules.HR.Application.Leave.CancelLeave;

public class CancelLeaveCommandValidator : AbstractValidator<CancelLeaveCommand>
{
    public CancelLeaveCommandValidator()
    {
        RuleFor(x => x.LeaveRequestId).NotEmpty();
    }
}
