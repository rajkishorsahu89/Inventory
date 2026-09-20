using FluentValidation;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.RejectSalaryRevision;

public class RejectSalaryRevisionCommandValidator : AbstractValidator<RejectSalaryRevisionCommand>
{
    public RejectSalaryRevisionCommandValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.RejectionReason).NotEmpty().MaximumLength(1000);
    }
}
