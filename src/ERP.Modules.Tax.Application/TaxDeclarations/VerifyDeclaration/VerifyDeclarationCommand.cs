using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.VerifyDeclaration;

public record VerifyDeclarationCommand(Guid DeclarationId) : IRequest;
