using FluentValidation;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.SubmitPriorEmployerIncome;

public class SubmitPriorEmployerIncomeCommandValidator : AbstractValidator<SubmitPriorEmployerIncomeCommand>
{
    public SubmitPriorEmployerIncomeCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.FinancialYearStartYear).GreaterThanOrEqualTo(2000);
        RuleFor(x => x.EmployerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IncomeEarned).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxDeducted).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.IncomeEarned)
            .WithMessage("Tax deducted cannot exceed income earned.");
    }
}
