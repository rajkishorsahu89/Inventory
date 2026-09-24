using FluentValidation;

namespace ERP.Modules.Crm.Application.Activities.LogActivityForLead;

public class LogActivityForLeadCommandValidator : AbstractValidator<LogActivityForLeadCommand>
{
    public LogActivityForLeadCommandValidator()
    {
        RuleFor(x => x.LeadId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Notes).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Subject).MaximumLength(200);
    }
}
