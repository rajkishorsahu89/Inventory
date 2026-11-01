using MediatR;

namespace ERP.Modules.HR.Application.ShiftRota.UpsertShiftRotaEntry;

public record UpsertShiftRotaEntryCommand(Guid EmployeeId, Guid ShiftId, DateOnly Date) : IRequest<Guid>;
