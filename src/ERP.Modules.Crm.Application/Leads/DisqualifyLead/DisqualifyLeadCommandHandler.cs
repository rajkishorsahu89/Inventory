using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.DisqualifyLead;

public class DisqualifyLeadCommandHandler : IRequestHandler<DisqualifyLeadCommand>
{
    private readonly ILeadRepository _leadRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DisqualifyLeadCommandHandler(ILeadRepository leadRepository, IUnitOfWork unitOfWork)
    {
        _leadRepository = leadRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DisqualifyLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await _leadRepository.GetById(request.LeadId, cancellationToken)
            ?? throw new DomainException("Lead not found.");

        lead.Disqualify();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
