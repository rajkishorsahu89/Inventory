using ERP.Modules.Tax.Domain.TaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.CreateTaxSlab;

public record CreateTaxSlabCommand(int FinancialYearStartYear, TaxRegime Regime, decimal MinIncome, decimal? MaxIncome, decimal Rate) : IRequest<Guid>;
