using FluentValidation;

namespace ERP.Modules.HR.Application.EmployeeCases.DismissEmployeeCase;

public class DismissEmployeeCaseCommandValidator : AbstractValidator<DismissEmployeeCaseCommand>
{
    public DismissEmployeeCaseCommandValidator()
    {
        RuleFor(x => x.CaseId).NotEmpty();
        RuleFor(x => x.ResolutionNotes).NotEmpty().MaximumLength(4000);
    }
}
