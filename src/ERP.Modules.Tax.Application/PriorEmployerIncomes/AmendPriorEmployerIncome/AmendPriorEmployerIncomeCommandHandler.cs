using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.AmendPriorEmployerIncome;

public class AmendPriorEmployerIncomeCommandHandler : IRequestHandler<AmendPriorEmployerIncomeCommand>
{
    private readonly IPriorEmployerIncomeRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public AmendPriorEmployerIncomeCommandHandler(IPriorEmployerIncomeRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AmendPriorEmployerIncomeCommand request, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Entry not found.");

        if (entry.EmployeeId != request.EmployeeId)
            throw new DomainException("You can only amend your own entries.");

        entry.AmendAndResubmit(request.EmployerName, request.IncomeEarned, request.TaxDeducted);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
