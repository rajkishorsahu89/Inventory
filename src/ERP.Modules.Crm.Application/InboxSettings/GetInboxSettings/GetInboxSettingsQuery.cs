using MediatR;

namespace ERP.Modules.Crm.Application.InboxSettings.GetInboxSettings;

public record GetInboxSettingsQuery : IRequest<IReadOnlyList<InboxSettingDto>>;
