namespace ERP.Modules.HR.Application.Employees.ImportEmployees;

// RowNumber matches what a person sees opening the file in a spreadsheet
// (1 = header row, so the first data row is 2) — not a 0-based array index,
// since the error is meant to point them back at the exact line to fix.
public record ImportRowError(int RowNumber, string Email, string Message);

public record ImportEmployeesResult(int TotalRows, int SuccessCount, IReadOnlyList<ImportRowError> Errors);
