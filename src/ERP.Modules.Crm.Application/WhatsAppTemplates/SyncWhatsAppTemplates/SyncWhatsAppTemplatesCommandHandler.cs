using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.InboxSettings;
using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.SyncWhatsAppTemplates;

public class SyncWhatsAppTemplatesCommandHandler : IRequestHandler<SyncWhatsAppTemplatesCommand, SyncWhatsAppTemplatesResult>
{
    private readonly IInboxChannelSettingRepository _settingRepo;
    private readonly IWhatsAppTemplateRepository _templateRepo;
    private readonly IMetaGraphClient _meta;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _uow;

    public SyncWhatsAppTemplatesCommandHandler(
        IInboxChannelSettingRepository settingRepo,
        IWhatsAppTemplateRepository templateRepo,
        IMetaGraphClient meta,
        ITenantContext tenant,
        IUnitOfWork uow)
    {
        _settingRepo = settingRepo;
        _templateRepo = templateRepo;
        _meta = meta;
        _tenant = tenant;
        _uow = uow;
    }

    public async Task<SyncWhatsAppTemplatesResult> Handle(SyncWhatsAppTemplatesCommand request, CancellationToken ct)
    {
        if (request.Channel is "FacebookMessenger" or "Instagram")
            throw new DomainException(
                $"Meta does not provide pre-approved template sync for {(request.Channel == "Instagram" ? "Instagram" : "Messenger")}. " +
                "Create templates manually using the New Template button.");

        var setting = await _settingRepo.GetByChannelAsync(Channel.WhatsApp, ct)
            ?? throw new DomainException("WhatsApp channel is not configured.");

        if (string.IsNullOrWhiteSpace(setting.WabaId))
            throw new DomainException("WhatsApp Business Account ID (WABA ID) is not set. Add it in Inbox Settings.");

        if (string.IsNullOrWhiteSpace(setting.AccessToken))
            throw new DomainException("WhatsApp Access Token is not configured.");

        var metaTemplates = await _meta.GetApprovedTemplatesAsync(setting.WabaId, setting.AccessToken, ct);

        int added = 0, updated = 0;

        foreach (var mt in metaTemplates)
        {
            var existing = await _templateRepo.GetByMetaIdAsync(mt.Id, ct);
            if (existing is null)
            {
                var tpl = WhatsAppMessageTemplate.Create(_tenant.TenantId, "WhatsApp", mt.Name, mt.Language, mt.Category, mt.BodyText);
                tpl.SyncFromMeta(mt.Id, mt.Name, mt.Language, mt.Category, mt.BodyText, mt.ButtonsJson);
                await _templateRepo.AddAsync(tpl, ct);
                added++;
            }
            else
            {
                existing.SyncFromMeta(mt.Id, mt.Name, mt.Language, mt.Category, mt.BodyText, mt.ButtonsJson);
                updated++;
            }
        }

        await _uow.SaveChangesAsync(ct);
        return new SyncWhatsAppTemplatesResult(added, updated, metaTemplates.Count);
    }
}
