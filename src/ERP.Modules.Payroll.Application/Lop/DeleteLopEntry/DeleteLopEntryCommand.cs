using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.DeleteLopEntry;

public record DeleteLopEntryCommand(Guid Id) : IRequest;
