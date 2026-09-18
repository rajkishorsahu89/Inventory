using MediatR;

namespace ERP.Modules.HR.Application.Employees.ImportEmployees;

public record ImportEmployeesCommand(string CsvContent) : IRequest<ImportEmployeesResult>;
