using MediatR;

namespace ERP.Modules.Crm.Application.Leads.GetLeads;

public class GetLeadsQueryHandler : IRequestHandler<GetLeadsQuery, IReadOnlyList<LeadDto>>
{
    private readonly ILeadReadService _leadReadService;

    public GetLeadsQueryHandler(ILeadReadService leadReadService)
    {
        _leadReadService = leadReadService;
    }

    public Task<IReadOnlyList<LeadDto>> Handle(GetLeadsQuery request, CancellationToken cancellationToken)
        => _leadReadService.GetAll(cancellationToken);
}
