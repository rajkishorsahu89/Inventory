using MediatR;

namespace ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimate;

public record GetGratuityEstimateQuery(Guid EmployeeId, DateOnly AsOfDate) : IRequest<GratuityEstimateDto>;
