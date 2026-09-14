using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Domain.Loans;
using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.RejectLoan;

public class RejectLoanCommandHandler : IRequestHandler<RejectLoanCommand>
{
    private readonly ILoanRepository _loanRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectLoanCommandHandler(ILoanRepository loanRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _loanRepository = loanRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await _loanRepository.GetById(request.LoanId, cancellationToken)
            ?? throw new DomainException("Loan not found.");

        loan.Reject(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
