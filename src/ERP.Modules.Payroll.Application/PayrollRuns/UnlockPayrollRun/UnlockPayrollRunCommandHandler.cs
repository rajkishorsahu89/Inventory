using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.UnlockPayrollRun;

public class UnlockPayrollRunCommandHandler : IRequestHandler<UnlockPayrollRunCommand>
{
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UnlockPayrollRunCommandHandler(IPayrollRunRepository payrollRunRepository, IUnitOfWork unitOfWork)
    {
        _payrollRunRepository = payrollRunRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UnlockPayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRunRepository.GetById(request.RunId, cancellationToken)
            ?? throw new DomainException("Payroll run not found.");

        run.Unlock();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
