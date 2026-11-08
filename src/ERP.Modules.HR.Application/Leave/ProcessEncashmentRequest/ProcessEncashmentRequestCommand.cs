using MediatR;

namespace ERP.Modules.HR.Application.Leave.ProcessEncashmentRequest;

public record ProcessEncashmentRequestCommand(Guid Id) : IRequest;
