using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.GetProfessionalTaxSlabs;

public class GetProfessionalTaxSlabsQueryHandler : IRequestHandler<GetProfessionalTaxSlabsQuery, IReadOnlyList<ProfessionalTaxSlabDto>>
{
    private readonly IProfessionalTaxSlabReadService _readService;

    public GetProfessionalTaxSlabsQueryHandler(IProfessionalTaxSlabReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ProfessionalTaxSlabDto>> Handle(GetProfessionalTaxSlabsQuery request, CancellationToken cancellationToken)
        => _readService.Get(request.State, cancellationToken);
}
