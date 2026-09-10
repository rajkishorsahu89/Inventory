namespace ERP.Modules.HR.Application.Employees.PriorEmployment;

public record PriorEmploymentDto(
    Guid Id,
    string CompanyName,
    string JobTitle,
    DateOnly StartDate,
    DateOnly? EndDate);
