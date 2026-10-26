namespace ERP.Modules.HR.Application.Employees.Nominations;

public record EmployeeNominationDto(
    Guid Id,
    string Name,
    string Relationship,
    decimal SharePercentage,
    string NominationType,
    DateOnly? DateOfBirth);
