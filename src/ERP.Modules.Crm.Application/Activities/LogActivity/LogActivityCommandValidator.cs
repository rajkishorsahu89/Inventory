using FluentValidation;

namespace ERP.Modules.Crm.Application.Activities.LogActivity;

public class LogActivityCommandValidator : AbstractValidator<LogActivityCommand>
{
    public LogActivityCommandValidator()
    {
        RuleFor(x => x.OpportunityId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Notes).NotEmpty().MaximumLength(2000);
    }
}
