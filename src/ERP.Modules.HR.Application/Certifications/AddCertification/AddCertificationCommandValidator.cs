using FluentValidation;

namespace ERP.Modules.HR.Application.Certifications.AddCertification;

public class AddCertificationCommandValidator : AbstractValidator<AddCertificationCommand>
{
    public AddCertificationCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IssuingOrganization).MaximumLength(200);
        RuleFor(x => x.IssuedOn).NotEmpty();
    }
}
