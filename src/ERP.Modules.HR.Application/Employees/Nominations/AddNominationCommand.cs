using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public record AddNominationCommand(
    Guid EmployeeId,
    string Name,
    string Relationship,
    decimal SharePercentage,
    string NominationType,
    DateOnly? DateOfBirth) : IRequest<Guid>;
