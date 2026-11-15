using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.InboxSettings;
using MediatR;

namespace ERP.Modules.Crm.Application.InboxSettings.SaveInboxSetting;

public class SaveInboxSettingCommandHandler : IRequestHandler<SaveInboxSettingCommand>
{
    private readonly IInboxChannelSettingRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ERP.BuildingBlocks.MultiTenancy.ITenantContext _tenantContext;

    public SaveInboxSettingCommandHandler(
        IInboxChannelSettingRepository repo,
        IUnitOfWork uow,
        ERP.BuildingBlocks.MultiTenancy.ITenantContext tenantContext)
    {
        _repo = repo;
        _uow = uow;
        _tenantContext = tenantContext;
    }

    public async Task Handle(SaveInboxSettingCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<Channel>(request.Channel, out var channel))
            throw new DomainException($"Unknown channel: {request.Channel}");

        var setting = await _repo.GetByChannelAsync(channel, cancellationToken);
        if (setting is null)
        {
            setting = InboxChannelSetting.Create(_tenantContext.TenantId, channel);
            _repo.Add(setting);
        }

        switch (channel)
        {
            case Channel.WhatsApp:
                setting.UpdateWhatsApp(
                    request.PhoneNumberId ?? "",
                    request.WabaId ?? "",
                    request.AccessToken ?? "",
                    request.AppSecret ?? "",
                    request.WebhookVerifyToken ?? "",
                    request.IsEnabled);
                break;

            case Channel.Instagram:
                setting.UpdateInstagram(
                    request.PageId ?? "",
                    request.AccessToken ?? "",
                    request.AppSecret ?? "",
                    request.WebhookVerifyToken ?? "",
                    request.IsEnabled);
                break;

            case Channel.Email:
                setting.UpdateEmail(
                    request.SmtpHost ?? "",
                    request.SmtpPort ?? 587,
                    request.SmtpUseSsl,
                    request.SmtpUser ?? "",
                    request.SmtpPassword ?? "",
                    request.FromAddress ?? "",
                    request.FromName ?? "",
                    request.IsEnabled);
                break;
        }

        await _uow.SaveChangesAsync(cancellationToken);
    }
}
