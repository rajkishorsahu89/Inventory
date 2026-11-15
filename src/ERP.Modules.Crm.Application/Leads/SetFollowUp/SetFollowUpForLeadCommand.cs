using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.SetFollowUp;

public record SetFollowUpForLeadCommand(Guid LeadId, DateTime? FollowUpAt) : IRequest;

public class SetFollowUpForLeadCommandHandler : IRequestHandler<SetFollowUpForLeadCommand>
{
    private readonly ILeadRepository _leads;
    private readonly IUnitOfWork _uow;

    public SetFollowUpForLeadCommandHandler(ILeadRepository leads, IUnitOfWork uow)
    {
        _leads = leads;
        _uow = uow;
    }

    public async Task Handle(SetFollowUpForLeadCommand request, CancellationToken ct)
    {
        var lead = await _leads.GetById(request.LeadId, ct)
            ?? throw new DomainException("Lead not found.");
        lead.SetFollowUp(request.FollowUpAt);
        await _uow.SaveChangesAsync(ct);
    }
}
