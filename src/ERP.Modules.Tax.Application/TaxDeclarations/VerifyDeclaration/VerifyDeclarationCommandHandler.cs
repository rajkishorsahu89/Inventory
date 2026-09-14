using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.VerifyDeclaration;

public class VerifyDeclarationCommandHandler : IRequestHandler<VerifyDeclarationCommand>
{
    private readonly IEmployeeTaxDeclarationRepository _declarationRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public VerifyDeclarationCommandHandler(
        IEmployeeTaxDeclarationRepository declarationRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _declarationRepository = declarationRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(VerifyDeclarationCommand request, CancellationToken cancellationToken)
    {
        var declaration = await _declarationRepository.GetById(request.DeclarationId, cancellationToken)
            ?? throw new DomainException("Declaration not found.");

        declaration.Verify(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
