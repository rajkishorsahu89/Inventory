using FluentValidation;

namespace ERP.Modules.Tax.Application.TaxDeclarations.SubmitDeclaration;

public class SubmitDeclarationCommandValidator : AbstractValidator<SubmitDeclarationCommand>
{
    public SubmitDeclarationCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.FinancialYearStartYear).GreaterThanOrEqualTo(2000);
        RuleFor(x => x.RentPaidAnnual).GreaterThanOrEqualTo(0);
    }
}
