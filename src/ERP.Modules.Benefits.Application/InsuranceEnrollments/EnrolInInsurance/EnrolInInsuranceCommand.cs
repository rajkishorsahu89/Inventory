using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.EnrolInInsurance;

public record EnrolInInsuranceCommand(Guid EmployeeId, Guid PlanId) : IRequest<Guid>;
