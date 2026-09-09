using FluentValidation;

namespace ERP.Modules.HR.Application.Leave.ApproveLeave;

public class ApproveLeaveCommandValidator : AbstractValidator<ApproveLeaveCommand>
{
    public ApproveLeaveCommandValidator()
    {
        RuleFor(x => x.LeaveRequestId).NotEmpty();
    }
}
