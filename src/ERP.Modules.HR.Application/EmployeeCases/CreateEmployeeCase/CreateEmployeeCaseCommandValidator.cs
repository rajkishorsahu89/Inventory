using ERP.Modules.HR.Domain.EmployeeCases;
using FluentValidation;

namespace ERP.Modules.HR.Application.EmployeeCases.CreateEmployeeCase;

public class CreateEmployeeCaseCommandValidator : AbstractValidator<CreateEmployeeCaseCommand>
{
    public CreateEmployeeCaseCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.RelatedParty).MaximumLength(200);
        RuleFor(x => x.Type).IsEnumName(typeof(EmployeeCaseType), caseSensitive: false);
    }
}
