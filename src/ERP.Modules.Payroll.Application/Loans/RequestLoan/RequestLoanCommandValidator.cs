using FluentValidation;

namespace ERP.Modules.Payroll.Application.Loans.RequestLoan;

public class RequestLoanCommandValidator : AbstractValidator<RequestLoanCommand>
{
    public RequestLoanCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.PrincipalAmount).GreaterThan(0);
        RuleFor(x => x.MonthlyEmi).GreaterThan(0).LessThanOrEqualTo(x => x.PrincipalAmount);
        RuleFor(x => x.Purpose).NotEmpty().MaximumLength(500);
    }
}
