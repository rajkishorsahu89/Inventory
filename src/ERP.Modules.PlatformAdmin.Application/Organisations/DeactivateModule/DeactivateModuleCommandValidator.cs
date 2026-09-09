using FluentValidation;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.DeactivateModule;

public class DeactivateModuleCommandValidator : AbstractValidator<DeactivateModuleCommand>
{
    public DeactivateModuleCommandValidator()
    {
        RuleFor(x => x.OrganisationId).NotEmpty();
        RuleFor(x => x.ModuleCode).NotEmpty().MaximumLength(50);
    }
}
