using FluentValidation;

namespace ERP.Modules.Tax.Application.TaxSlabs.UpdateTaxSlab;

public class UpdateTaxSlabCommandValidator : AbstractValidator<UpdateTaxSlabCommand>
{
    public UpdateTaxSlabCommandValidator()
    {
        RuleFor(x => x.TaxSlabId).NotEmpty();
        RuleFor(x => x.MinIncome).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxIncome).GreaterThan(x => x.MinIncome).When(x => x.MaxIncome is not null);
        RuleFor(x => x.Rate).InclusiveBetween(0m, 1m);
    }
}
