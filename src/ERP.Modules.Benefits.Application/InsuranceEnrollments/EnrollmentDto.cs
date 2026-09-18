namespace ERP.Modules.Benefits.Application.InsuranceEnrollments;

public record EnrollmentDto(
    Guid Id, Guid EmployeeId, Guid PlanId, string PlanName, string PlanType, decimal MonthlyPremium,
    string Status, DateTime EnrolledAt, DateTime? CancelledAt);
