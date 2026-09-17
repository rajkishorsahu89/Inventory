using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.RejectPriorEmployerIncome;

public class RejectPriorEmployerIncomeCommandHandler : IRequestHandler<RejectPriorEmployerIncomeCommand>
{
    private readonly IPriorEmployerIncomeRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectPriorEmployerIncomeCommandHandler(
        IPriorEmployerIncomeRepository repository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectPriorEmployerIncomeCommand request, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Entry not found.");

        entry.Reject(_currentUserContext.UserId, request.Reason);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
