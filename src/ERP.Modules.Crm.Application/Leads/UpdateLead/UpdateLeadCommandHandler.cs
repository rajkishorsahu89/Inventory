using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.UpdateLead;

public class UpdateLeadCommandHandler : IRequestHandler<UpdateLeadCommand>
{
    private readonly ILeadRepository _leadRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateLeadCommandHandler(ILeadRepository leadRepository, IUnitOfWork unitOfWork)
    {
        _leadRepository = leadRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await _leadRepository.GetById(request.LeadId, cancellationToken)
            ?? throw new DomainException("Lead not found.");

        lead.Update(request.FirstName, request.LastName, request.Company, request.Email, request.Phone, request.Source, request.CampaignName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
