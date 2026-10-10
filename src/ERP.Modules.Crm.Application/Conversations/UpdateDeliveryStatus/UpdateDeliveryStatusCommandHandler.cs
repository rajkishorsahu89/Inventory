using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.UpdateDeliveryStatus;

public class UpdateDeliveryStatusCommandHandler : IRequestHandler<UpdateDeliveryStatusCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public UpdateDeliveryStatusCommandHandler(IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(UpdateDeliveryStatusCommand request, CancellationToken cancellationToken)
    {
        var msg = await _repo.GetMessageByExternalIdAsync(request.ExternalMessageId, cancellationToken);
        if (msg is null) return;

        if (request.Status == "delivered") msg.MarkDelivered();
        else if (request.Status == "read") msg.MarkRead();

        await _uow.SaveChangesAsync(cancellationToken);
    }
}
