using MediatR;

namespace ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimates;

public record GetGratuityEstimatesQuery(DateOnly AsOfDate) : IRequest<IReadOnlyList<GratuityEstimateSummaryDto>>;
