using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.PriorEmployment;

public class AddPriorEmploymentCommandValidator : AbstractValidator<AddPriorEmploymentCommand>
{
    public AddPriorEmploymentCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StartDate).NotEmpty();
    }
}
