using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.GetTaxSlabs;

public class GetTaxSlabsQueryHandler : IRequestHandler<GetTaxSlabsQuery, IReadOnlyList<TaxSlabDto>>
{
    private readonly ITaxSlabReadService _readService;

    public GetTaxSlabsQueryHandler(ITaxSlabReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<TaxSlabDto>> Handle(GetTaxSlabsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
