using FluentValidation;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.RequestSalaryRevision;

public class RequestSalaryRevisionCommandValidator : AbstractValidator<RequestSalaryRevisionCommand>
{
    public RequestSalaryRevisionCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.ProposedBasic).GreaterThan(0);
        RuleFor(x => x.ProposedHra).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ProposedSpecialAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EffectiveFrom).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
