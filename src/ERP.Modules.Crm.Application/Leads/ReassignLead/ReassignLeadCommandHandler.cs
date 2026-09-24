using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.ReassignLead;

public class ReassignLeadCommandHandler : IRequestHandler<ReassignLeadCommand>
{
    private readonly ILeadRepository _leadRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReassignLeadCommandHandler(ILeadRepository leadRepository, IUnitOfWork unitOfWork)
    {
        _leadRepository = leadRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReassignLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await _leadRepository.GetById(request.LeadId, cancellationToken)
            ?? throw new DomainException("Lead not found.");

        lead.Reassign(request.NewOwnerId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
