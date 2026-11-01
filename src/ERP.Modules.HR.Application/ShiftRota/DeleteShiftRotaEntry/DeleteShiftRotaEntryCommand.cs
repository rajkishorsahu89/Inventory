using MediatR;

namespace ERP.Modules.HR.Application.ShiftRota.DeleteShiftRotaEntry;

public record DeleteShiftRotaEntryCommand(Guid Id) : IRequest;
