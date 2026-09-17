using FluentValidation;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.UpdateProfessionalTaxSlab;

public class UpdateProfessionalTaxSlabCommandValidator : AbstractValidator<UpdateProfessionalTaxSlabCommand>
{
    public UpdateProfessionalTaxSlabCommandValidator()
    {
        RuleFor(x => x.ProfessionalTaxSlabId).NotEmpty();
        RuleFor(x => x.MinIncome).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxIncome).GreaterThan(x => x.MinIncome).When(x => x.MaxIncome is not null);
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0);
    }
}
