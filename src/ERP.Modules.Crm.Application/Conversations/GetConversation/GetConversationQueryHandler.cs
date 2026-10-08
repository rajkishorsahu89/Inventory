using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetConversation;

public class GetConversationQueryHandler : IRequestHandler<GetConversationQuery, ConversationDetailDto?>
{
    private readonly IConversationReadService _readService;

    public GetConversationQueryHandler(IConversationReadService readService)
        => _readService = readService;

    public Task<ConversationDetailDto?> Handle(GetConversationQuery request, CancellationToken cancellationToken)
        => _readService.GetByIdAsync(request.Id, cancellationToken);
}
