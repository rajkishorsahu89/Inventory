using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.CloseDeclarationWindow;

public record CloseDeclarationWindowCommand(Guid WindowId, Guid ClosedByUserId) : IRequest;
