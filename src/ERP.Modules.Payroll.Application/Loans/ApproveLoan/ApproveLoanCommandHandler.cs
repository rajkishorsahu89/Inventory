using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Domain.Loans;
using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.ApproveLoan;

public class ApproveLoanCommandHandler : IRequestHandler<ApproveLoanCommand>
{
    private readonly ILoanRepository _loanRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveLoanCommandHandler(ILoanRepository loanRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _loanRepository = loanRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApproveLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await _loanRepository.GetById(request.LoanId, cancellationToken)
            ?? throw new DomainException("Loan not found.");

        // Re-checked here even though RequestLoanCommandHandler already checks this
        // at submission time — a second Pending request for the same employee can
        // still exist and reach Approve, which would otherwise fail as an unmapped
        // 500 against the filtered unique index instead of a clean 400.
        if (await _loanRepository.HasActiveLoan(loan.EmployeeId, cancellationToken))
            throw new DomainException("This employee already has an active loan.");

        loan.Approve(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
