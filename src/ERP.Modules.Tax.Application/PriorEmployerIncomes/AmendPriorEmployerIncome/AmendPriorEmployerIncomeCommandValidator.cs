using FluentValidation;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.AmendPriorEmployerIncome;

public class AmendPriorEmployerIncomeCommandValidator : AbstractValidator<AmendPriorEmployerIncomeCommand>
{
    public AmendPriorEmployerIncomeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.EmployerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IncomeEarned).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxDeducted).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.IncomeEarned)
            .WithMessage("Tax deducted cannot exceed income earned.");
    }
}
