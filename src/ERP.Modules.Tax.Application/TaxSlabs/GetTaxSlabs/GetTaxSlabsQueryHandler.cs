using ERP.BuildingBlocks.Time;
using ERP.Modules.Tax.Domain.TaxSlabs;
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
    {
        var financialYearStartYear = request.FinancialYearStartYear ?? FinancialYear.Current(DateOnly.FromDateTime(DateTime.UtcNow));
        var regime = request.Regime ?? TaxRegime.Old;

        return _readService.Get(financialYearStartYear, regime, cancellationToken);
    }
}
