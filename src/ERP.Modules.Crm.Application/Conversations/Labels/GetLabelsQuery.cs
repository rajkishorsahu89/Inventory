using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.Labels;

public record GetLabelsQuery : IRequest<IReadOnlyList<ConversationLabelDto>>;

public class GetLabelsQueryHandler : IRequestHandler<GetLabelsQuery, IReadOnlyList<ConversationLabelDto>>
{
    private readonly ERP.Modules.Crm.Domain.Conversations.IConversationLabelRepository _repo;

    public GetLabelsQueryHandler(ERP.Modules.Crm.Domain.Conversations.IConversationLabelRepository repo)
        => _repo = repo;

    public async Task<IReadOnlyList<ConversationLabelDto>> Handle(GetLabelsQuery request, CancellationToken cancellationToken)
    {
        var labels = await _repo.GetAllAsync(cancellationToken);
        return labels.Select(l => new ConversationLabelDto(l.Id, l.Name, l.Color)).ToList();
    }
}
