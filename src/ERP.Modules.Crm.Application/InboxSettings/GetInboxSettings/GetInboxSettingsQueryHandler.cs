using MediatR;

namespace ERP.Modules.Crm.Application.InboxSettings.GetInboxSettings;

public class GetInboxSettingsQueryHandler : IRequestHandler<GetInboxSettingsQuery, IReadOnlyList<InboxSettingDto>>
{
    private readonly IInboxSettingReadService _readService;

    public GetInboxSettingsQueryHandler(IInboxSettingReadService readService) => _readService = readService;

    public Task<IReadOnlyList<InboxSettingDto>> Handle(GetInboxSettingsQuery request, CancellationToken cancellationToken)
        => _readService.GetAllAsync(cancellationToken);
}
