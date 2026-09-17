using FluentValidation;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;

public class SubmitDeclarationCommandValidator : AbstractValidator<SubmitDeclarationCommand>
{
    public SubmitDeclarationCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.FinancialYearStartYear).GreaterThanOrEqualTo(2000);
        RuleFor(x => x.RentPaidAnnual).GreaterThanOrEqualTo(0);
        // No upper bound on the individual 80C amounts or their sum — only the
        // resulting DEDUCTION is capped (at 1,50,000), computed by the entity, not
        // what an employee is allowed to declare having invested.
        RuleFor(x => x.PpfAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ElssAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LifeInsurancePremiumAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.HomeLoanPrincipalAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TuitionFeesAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.OtherSection80CAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Section80DSelfAndFamily).InclusiveBetween(0, 25_000);
        RuleFor(x => x.Section80DParents).InclusiveBetween(0, 50_000);
        RuleFor(x => x.Regime).IsInEnum();
    }
}
