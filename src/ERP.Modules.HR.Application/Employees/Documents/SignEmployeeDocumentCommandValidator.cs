using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.Documents;

public class SignEmployeeDocumentCommandValidator : AbstractValidator<SignEmployeeDocumentCommand>
{
    public SignEmployeeDocumentCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.SignatureName).NotEmpty().MaximumLength(255);
    }
}
