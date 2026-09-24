using FluentValidation;

namespace ERP.Modules.Crm.Application.Activities.LogActivityForContact;

public class LogActivityForContactCommandValidator : AbstractValidator<LogActivityForContactCommand>
{
    public LogActivityForContactCommandValidator()
    {
        RuleFor(x => x.ContactId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Notes).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Subject).MaximumLength(200);
    }
}
