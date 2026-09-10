namespace ERP.Modules.Tax.Application.TaxSlabs;

public interface ITaxSlabReadService
{
    Task<IReadOnlyList<TaxSlabDto>> GetAll(CancellationToken cancellationToken);
}
