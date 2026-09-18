using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.ApprovePayrollRun;

public class ApprovePayrollRunCommandHandler : IRequestHandler<ApprovePayrollRunCommand>
{
    private readonly IPayrollRunRepository _payrollRunRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public ApprovePayrollRunCommandHandler(
        IPayrollRunRepository payrollRunRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _payrollRunRepository = payrollRunRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApprovePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var payrollRun = await _payrollRunRepository.GetById(request.PayrollRunId, cancellationToken)
            ?? throw new DomainException("Payroll run not found.");

        payrollRun.Complete(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
