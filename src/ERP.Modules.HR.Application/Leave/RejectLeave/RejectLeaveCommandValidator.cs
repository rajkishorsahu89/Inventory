using FluentValidation;

namespace ERP.Modules.HR.Application.Leave.RejectLeave;

public class RejectLeaveCommandValidator : AbstractValidator<RejectLeaveCommand>
{
    public RejectLeaveCommandValidator()
    {
        RuleFor(x => x.LeaveRequestId).NotEmpty();
    }
}
