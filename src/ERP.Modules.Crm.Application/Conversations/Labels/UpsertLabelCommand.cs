using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.Labels;

public record UpsertLabelCommand(Guid? Id, string Name, string Color) : IRequest<ConversationLabelDto>;

public class UpsertLabelCommandHandler : IRequestHandler<UpsertLabelCommand, ConversationLabelDto>
{
    private readonly IConversationLabelRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantContext _tenant;

    public UpsertLabelCommandHandler(IConversationLabelRepository repo, IUnitOfWork uow, ITenantContext tenant)
    {
        _repo = repo;
        _uow = uow;
        _tenant = tenant;
    }

    public async Task<ConversationLabelDto> Handle(UpsertLabelCommand request, CancellationToken cancellationToken)
    {
        ConversationLabel label;
        if (request.Id.HasValue)
        {
            label = await _repo.GetByIdAsync(request.Id.Value, cancellationToken)
                ?? throw new InvalidOperationException("Label not found.");
            label.Update(request.Name, request.Color);
        }
        else
        {
            label = ConversationLabel.Create(_tenant.TenantId, request.Name, request.Color);
            _repo.Add(label);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return new ConversationLabelDto(label.Id, label.Name, label.Color);
    }
}
