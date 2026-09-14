namespace ERP.Modules.Tax.Application.TaxSlabs;

public record TaxSlabDto(Guid Id, int FinancialYearStartYear, string Regime, decimal MinIncome, decimal? MaxIncome, decimal Rate);
