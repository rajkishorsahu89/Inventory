using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetMyProfile;

// No parameters by design — "me" is resolved server-side from the caller's own
// identity (§ESS), never from a client-supplied employeeId.
public record GetMyProfileQuery : IRequest<EmployeeDto?>;
