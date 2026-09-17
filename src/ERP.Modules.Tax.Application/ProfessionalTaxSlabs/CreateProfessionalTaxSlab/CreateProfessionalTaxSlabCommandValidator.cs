using FluentValidation;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.CreateProfessionalTaxSlab;

public class CreateProfessionalTaxSlabCommandValidator : AbstractValidator<CreateProfessionalTaxSlabCommand>
{
    public CreateProfessionalTaxSlabCommandValidator()
    {
        RuleFor(x => x.State).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MinIncome).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxIncome).GreaterThan(x => x.MinIncome).When(x => x.MaxIncome is not null);
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0);
    }
}
