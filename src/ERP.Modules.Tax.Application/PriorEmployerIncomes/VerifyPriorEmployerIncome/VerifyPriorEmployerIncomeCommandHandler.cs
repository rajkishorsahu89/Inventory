using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.VerifyPriorEmployerIncome;

public class VerifyPriorEmployerIncomeCommandHandler : IRequestHandler<VerifyPriorEmployerIncomeCommand>
{
    private readonly IPriorEmployerIncomeRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public VerifyPriorEmployerIncomeCommandHandler(
        IPriorEmployerIncomeRepository repository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(VerifyPriorEmployerIncomeCommand request, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Entry not found.");

        entry.Verify(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
