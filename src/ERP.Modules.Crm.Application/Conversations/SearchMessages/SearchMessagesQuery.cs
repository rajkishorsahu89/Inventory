using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SearchMessages;

public record SearchMessagesQuery(string Q) : IRequest<IReadOnlyList<MessageSearchResultDto>>;

public class SearchMessagesQueryHandler : IRequestHandler<SearchMessagesQuery, IReadOnlyList<MessageSearchResultDto>>
{
    private readonly IConversationReadService _read;

    public SearchMessagesQueryHandler(IConversationReadService read) => _read = read;

    public Task<IReadOnlyList<MessageSearchResultDto>> Handle(SearchMessagesQuery request, CancellationToken cancellationToken)
        => _read.SearchMessagesAsync(request.Q, cancellationToken);
}
