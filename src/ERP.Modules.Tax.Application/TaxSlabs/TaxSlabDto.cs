namespace ERP.Modules.Tax.Application.TaxSlabs;

public record TaxSlabDto(Guid Id, decimal MinIncome, decimal? MaxIncome, decimal Rate);
