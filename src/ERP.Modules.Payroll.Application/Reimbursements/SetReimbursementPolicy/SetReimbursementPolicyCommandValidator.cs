using ERP.Modules.Payroll.Domain.Reimbursements;
using FluentValidation;

namespace ERP.Modules.Payroll.Application.Reimbursements.SetReimbursementPolicy;

public class SetReimbursementPolicyCommandValidator : AbstractValidator<SetReimbursementPolicyCommand>
{
    public SetReimbursementPolicyCommandValidator()
    {
        RuleFor(x => x.Category).IsEnumName(typeof(ReimbursementCategory), caseSensitive: false);
        RuleFor(x => x.AutoApproveLimit).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ReceiptRequiredAbove).GreaterThanOrEqualTo(0);
    }
}
