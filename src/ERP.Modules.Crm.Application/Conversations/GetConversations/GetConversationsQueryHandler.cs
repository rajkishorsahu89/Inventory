using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetConversations;

public class GetConversationsQueryHandler : IRequestHandler<GetConversationsQuery, IReadOnlyList<ConversationDto>>
{
    private readonly IConversationReadService _readService;

    public GetConversationsQueryHandler(IConversationReadService readService)
        => _readService = readService;

    public Task<IReadOnlyList<ConversationDto>> Handle(GetConversationsQuery request, CancellationToken cancellationToken)
        => _readService.GetAllAsync(request.Search, cancellationToken);
}
