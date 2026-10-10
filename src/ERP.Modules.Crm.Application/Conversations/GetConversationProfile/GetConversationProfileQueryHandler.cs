using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetConversationProfile;

public class GetConversationProfileQueryHandler : IRequestHandler<GetConversationProfileQuery, ConversationProfileDto?>
{
    private readonly IConversationProfileReadService _readService;

    public GetConversationProfileQueryHandler(IConversationProfileReadService readService)
        => _readService = readService;

    public Task<ConversationProfileDto?> Handle(GetConversationProfileQuery request, CancellationToken ct)
        => _readService.GetAsync(request.ConversationId, ct);
}
