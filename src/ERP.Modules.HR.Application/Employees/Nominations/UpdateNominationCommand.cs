using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public record UpdateNominationCommand(
    Guid NominationId,
    string Name,
    string Relationship,
    decimal SharePercentage,
    string NominationType,
    DateOnly? DateOfBirth) : IRequest;
