using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.UpdateLopEntry;

public record UpdateLopEntryCommand(Guid Id, decimal LopDays, string? Reason) : IRequest;
