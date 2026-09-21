using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.SetEmployeeProbation;

public class SetEmployeeProbationCommandValidator : AbstractValidator<SetEmployeeProbationCommand>
{
    public SetEmployeeProbationCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
    }
}
