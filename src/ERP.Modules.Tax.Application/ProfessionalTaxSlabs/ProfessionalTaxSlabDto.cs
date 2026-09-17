namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs;

public record ProfessionalTaxSlabDto(Guid Id, string State, decimal MinIncome, decimal? MaxIncome, decimal Amount);
