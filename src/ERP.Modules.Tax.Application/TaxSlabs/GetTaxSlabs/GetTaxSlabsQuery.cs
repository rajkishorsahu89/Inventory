using ERP.Modules.Tax.Domain.TaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.GetTaxSlabs;

// FinancialYearStartYear/Regime null = caller wants "today's" defaults; the handler
// resolves those against the current date server-side (Application layer is allowed
// to reach for "now" for a query default — unlike TaxCalculationService, which must
// only ever reason about the period it's explicitly given).
public record GetTaxSlabsQuery(int? FinancialYearStartYear, TaxRegime? Regime) : IRequest<IReadOnlyList<TaxSlabDto>>;
