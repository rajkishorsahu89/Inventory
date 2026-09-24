using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.UpdateMyPersonalDetails;

public class UpdateMyPersonalDetailsCommandValidator : AbstractValidator<UpdateMyPersonalDetailsCommand>
{
    public UpdateMyPersonalDetailsCommandValidator()
    {
        RuleFor(x => x.PersonalEmail).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.PersonalEmail));
        RuleFor(x => x.PersonalPhone).MaximumLength(30);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.EmergencyContactName).MaximumLength(200);
        RuleFor(x => x.EmergencyContactRelationship).MaximumLength(100);
        RuleFor(x => x.EmergencyContactPhone).MaximumLength(30);
    }
}
