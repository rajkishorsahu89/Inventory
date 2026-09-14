using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Application.Bonuses;
using ERP.Modules.Payroll.Application.Loans;
using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Domain.Bonuses;
using ERP.Modules.Payroll.Domain.Loans;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.ReversePayrollRun;

public class ReversePayrollRunCommandHandler : IRequestHandler<ReversePayrollRunCommand>
{
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly IBonusRepository _bonusRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReversePayrollRunCommandHandler(
        IPayrollRunRepository payrollRunRepository,
        ILoanRepository loanRepository,
        IReimbursementClaimRepository claimRepository,
        IBonusRepository bonusRepository,
        IUnitOfWork unitOfWork)
    {
        _payrollRunRepository = payrollRunRepository;
        _loanRepository = loanRepository;
        _claimRepository = claimRepository;
        _bonusRepository = bonusRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReversePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var payrollRun = await _payrollRunRepository.GetById(request.PayrollRunId, cancellationToken)
            ?? throw new DomainException("Payroll run not found.");

        payrollRun.Reverse(request.Reason);

        await LoanRepaymentReversal.Apply(payrollRun.Items, _loanRepository, cancellationToken);
        await ClaimPaymentReversal.Apply(payrollRun.Id, _claimRepository, cancellationToken);
        await BonusPaymentReversal.Apply(payrollRun.Id, _bonusRepository, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
