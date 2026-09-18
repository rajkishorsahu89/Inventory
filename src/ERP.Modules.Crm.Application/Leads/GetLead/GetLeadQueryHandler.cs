using ERP.Modules.Crm.Application.Leads.GetLeads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.GetLead;

public class GetLeadQueryHandler : IRequestHandler<GetLeadQuery, LeadDto?>
{
    private readonly ILeadReadService _leadReadService;

    public GetLeadQueryHandler(ILeadReadService leadReadService)
    {
        _leadReadService = leadReadService;
    }

    public Task<LeadDto?> Handle(GetLeadQuery request, CancellationToken cancellationToken)
        => _leadReadService.GetById(request.Id, cancellationToken);
}
