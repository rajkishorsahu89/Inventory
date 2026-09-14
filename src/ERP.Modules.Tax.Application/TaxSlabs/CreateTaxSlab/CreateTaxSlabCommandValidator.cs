using FluentValidation;

namespace ERP.Modules.Tax.Application.TaxSlabs.CreateTaxSlab;

public class CreateTaxSlabCommandValidator : AbstractValidator<CreateTaxSlabCommand>
{
    public CreateTaxSlabCommandValidator()
    {
        RuleFor(x => x.FinancialYearStartYear).GreaterThanOrEqualTo(2000);
        RuleFor(x => x.MinIncome).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxIncome).GreaterThan(x => x.MinIncome).When(x => x.MaxIncome is not null);
        RuleFor(x => x.Rate).InclusiveBetween(0m, 1m);
    }
}
