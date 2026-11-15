using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.MarkLeadContacted;

public record MarkLeadContactedCommand(Guid LeadId) : IRequest;

public class MarkLeadContactedCommandHandler : IRequestHandler<MarkLeadContactedCommand>
{
    private readonly ILeadRepository _leadRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MarkLeadContactedCommandHandler(ILeadRepository leadRepository, IUnitOfWork unitOfWork)
    {
        _leadRepository = leadRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(MarkLeadContactedCommand request, CancellationToken cancellationToken)
    {
        var lead = await _leadRepository.GetById(request.LeadId, cancellationToken)
            ?? throw new DomainException("Lead not found.");

        lead.MarkContacted();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
