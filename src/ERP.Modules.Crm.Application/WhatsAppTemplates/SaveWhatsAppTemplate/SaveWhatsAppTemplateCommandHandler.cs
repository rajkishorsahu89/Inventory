using ERP.Modules.Crm.Domain.InboxSettings;
using ERP.BuildingBlocks.MultiTenancy;
using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.SaveWhatsAppTemplate;

public class SaveWhatsAppTemplateCommandHandler : IRequestHandler<SaveWhatsAppTemplateCommand, WhatsAppTemplateDto>
{
    private readonly IWhatsAppTemplateRepository _repo;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _uow;

    public SaveWhatsAppTemplateCommandHandler(
        IWhatsAppTemplateRepository repo,
        ITenantContext tenant,
        IUnitOfWork uow)
    {
        _repo = repo;
        _tenant = tenant;
        _uow = uow;
    }

    public async Task<WhatsAppTemplateDto> Handle(SaveWhatsAppTemplateCommand request, CancellationToken cancellationToken)
    {
        WhatsAppMessageTemplate tpl;

        if (request.Id.HasValue)
        {
            tpl = await _repo.GetByIdAsync(request.Id.Value, cancellationToken)
                ?? throw new ERP.BuildingBlocks.Domain.DomainException("Template not found.");
            tpl.Update(request.Name, request.Language, request.Category, request.BodyText, request.IsActive);
        }
        else
        {
            tpl = WhatsAppMessageTemplate.Create(_tenant.TenantId, request.Channel, request.Name, request.Language, request.Category, request.BodyText);
            await _repo.AddAsync(tpl, cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return new WhatsAppTemplateDto(tpl.Id, tpl.Channel, tpl.Name, tpl.Language, tpl.Category, tpl.BodyText, tpl.IsActive);
    }
}
