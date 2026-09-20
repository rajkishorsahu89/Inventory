using FluentValidation;

namespace ERP.Modules.HR.Application.EmployeeCases.ResolveEmployeeCase;

public class ResolveEmployeeCaseCommandValidator : AbstractValidator<ResolveEmployeeCaseCommand>
{
    public ResolveEmployeeCaseCommandValidator()
    {
        RuleFor(x => x.CaseId).NotEmpty();
        RuleFor(x => x.ResolutionNotes).NotEmpty().MaximumLength(4000);
    }
}
