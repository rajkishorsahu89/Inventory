using FluentValidation;

namespace ERP.Modules.Payroll.Application.Reimbursements.SubmitClaim;

public class SubmitClaimCommandValidator : AbstractValidator<SubmitClaimCommand>
{
    public SubmitClaimCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.ClaimDate).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.InvoiceNumber).MaximumLength(100).When(x => x.InvoiceNumber != null);
    }
}
