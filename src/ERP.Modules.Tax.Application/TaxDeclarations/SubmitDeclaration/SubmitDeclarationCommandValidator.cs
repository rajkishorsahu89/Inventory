using FluentValidation;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;

public class SubmitDeclarationCommandValidator : AbstractValidator<SubmitDeclarationCommand>
{
    public SubmitDeclarationCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.FinancialYearStartYear).GreaterThanOrEqualTo(2000);
        RuleFor(x => x.RentPaidAnnual).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Section80CAmount).InclusiveBetween(0, 150_000);
        RuleFor(x => x.Section80DSelfAndFamily).InclusiveBetween(0, 25_000);
        RuleFor(x => x.Section80DParents).InclusiveBetween(0, 50_000);
        RuleFor(x => x.Regime).IsInEnum();
    }
}
