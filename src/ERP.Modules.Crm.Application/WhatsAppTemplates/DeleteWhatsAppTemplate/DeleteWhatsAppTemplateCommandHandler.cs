using ERP.Modules.Crm.Domain.InboxSettings;
using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.DeleteWhatsAppTemplate;

public class DeleteWhatsAppTemplateCommandHandler : IRequestHandler<DeleteWhatsAppTemplateCommand>
{
    private readonly IWhatsAppTemplateRepository _repo;
    private readonly IUnitOfWork _uow;

    public DeleteWhatsAppTemplateCommandHandler(IWhatsAppTemplateRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(DeleteWhatsAppTemplateCommand request, CancellationToken cancellationToken)
    {
        var tpl = await _repo.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Template not found.");
        _repo.Remove(tpl);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
