using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Offboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public class RecordExitInterviewCommandHandler : IRequestHandler<RecordExitInterviewCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IExitInterviewRepository _exitInterviewRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RecordExitInterviewCommandHandler(
        IEmployeeRepository employeeRepository,
        IExitInterviewRepository exitInterviewRepository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _exitInterviewRepository = exitInterviewRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(RecordExitInterviewCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        if (employee.Status != EmployeeStatus.Offboarded)
            throw new DomainException("Only offboarded employees can have an exit interview recorded.");

        if (await _exitInterviewRepository.GetByEmployeeId(request.EmployeeId, cancellationToken) is not null)
            throw new DomainException("An exit interview has already been recorded for this employee.");

        var reason = Enum.Parse<ExitReason>(request.Reason, ignoreCase: true);
        var sentiment = Enum.Parse<ExitSentiment>(request.Sentiment, ignoreCase: true);

        var interview = ExitInterview.Record(
            _tenantContext.TenantId, request.EmployeeId, reason, request.Feedback,
            request.RehireEligible, sentiment, _currentUserContext.UserId);

        await _exitInterviewRepository.Add(interview, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return interview.Id;
    }
}
