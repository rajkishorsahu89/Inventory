using ERP.Modules.Tax.Domain.TaxSlabs;

namespace ERP.Modules.Tax.Application.TaxSlabs;

public interface ITaxSlabReadService
{
    Task<IReadOnlyList<TaxSlabDto>> Get(int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken);
}
