using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetInboxAnalytics;

public class GetInboxAnalyticsQueryHandler : IRequestHandler<GetInboxAnalyticsQuery, InboxAnalyticsDto>
{
    private readonly IInboxAnalyticsReadService _readService;

    public GetInboxAnalyticsQueryHandler(IInboxAnalyticsReadService readService)
        => _readService = readService;

    public Task<InboxAnalyticsDto> Handle(GetInboxAnalyticsQuery request, CancellationToken ct)
        => _readService.GetAsync(request.Days, ct);
}
