using MediatR;

namespace ERP.Modules.HR.Application.Leave.RejectEncashmentRequest;

public record RejectEncashmentRequestCommand(Guid Id) : IRequest;
