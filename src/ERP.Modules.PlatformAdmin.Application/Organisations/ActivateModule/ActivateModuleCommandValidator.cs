using FluentValidation;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ActivateModule;

public class ActivateModuleCommandValidator : AbstractValidator<ActivateModuleCommand>
{
    public ActivateModuleCommandValidator()
    {
        RuleFor(x => x.OrganisationId).NotEmpty();
        RuleFor(x => x.ModuleCode).NotEmpty().MaximumLength(50);
    }
}
