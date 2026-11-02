using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.CreateLopEntry;

public record CreateLopEntryCommand(Guid EmployeeId, int Month, int Year, decimal LopDays, string? Reason) : IRequest<Guid>;
