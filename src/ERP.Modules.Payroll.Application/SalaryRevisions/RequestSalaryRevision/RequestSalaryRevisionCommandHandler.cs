using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.Payroll.Domain.SalaryRevisions;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.RequestSalaryRevision;

// Manager-only — the same ownership shape as HR's CreateReviewCommandHandler /
// ApproveTeamLeaveCommandHandler: the target employee's ManagerId must equal the
// caller's own Employee.Id, checked here rather than trusting the client to only
// ever request revisions for its own reports. Crosses into HR (IEmployeeReadService)
// the same way RunPayrollCommandHandler/GetGratuityEstimateQueryHandler already do —
// Payroll.Application already depends on HR.Application for employee lookups.
public class RequestSalaryRevisionCommandHandler : IRequestHandler<RequestSalaryRevisionCommand, Guid>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly ISalaryRevisionRequestRepository _revisionRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RequestSalaryRevisionCommandHandler(
        IEmployeeReadService employeeReadService,
        ISalaryStructureRepository salaryStructureRepository,
        ISalaryRevisionRequestRepository revisionRepository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _salaryStructureRepository = salaryStructureRepository;
        _revisionRepository = revisionRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(RequestSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var me = await _employeeReadService.GetByUserId(_currentUserContext.UserId, cancellationToken)
            ?? throw new DomainException("No employee record is linked to your account.");

        var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        if (employee.ManagerId != me.Id)
            throw new DomainException("You are not this employee's manager.");

        var current = await _salaryStructureRepository.GetCurrentByEmployeeId(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Set an initial salary structure before requesting a revision.");

        var revision = SalaryRevisionRequest.Request(
            _tenantContext.TenantId,
            request.EmployeeId,
            _currentUserContext.UserId,
            current.Basic, current.Hra, current.SpecialAllowance,
            request.ProposedBasic, request.ProposedHra, request.ProposedSpecialAllowance,
            request.EffectiveFrom,
            request.Reason);

        await _revisionRepository.Add(revision, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return revision.Id;
    }
}
