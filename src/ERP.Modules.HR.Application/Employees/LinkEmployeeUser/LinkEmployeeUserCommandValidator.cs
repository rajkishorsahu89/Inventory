using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.LinkEmployeeUser;

public class LinkEmployeeUserCommandValidator : AbstractValidator<LinkEmployeeUserCommand>
{
    public LinkEmployeeUserCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}
