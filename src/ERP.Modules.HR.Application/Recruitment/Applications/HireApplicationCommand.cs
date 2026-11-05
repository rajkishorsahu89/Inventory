using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record HireApplicationResult(Guid EmployeeId, decimal OfferedCtc);

// Bridges the recruitment pipeline into HR: on success, this application's
// candidate becomes a real Employee record. Department/Designation are taken
// from the job posting itself rather than asked for again — Branch and
// reporting manager are the only new decisions this step needs.
public record HireApplicationCommand(Guid Id, DateOnly DateOfJoining, Guid? BranchId, Guid? ManagerId) : IRequest<HireApplicationResult>;
