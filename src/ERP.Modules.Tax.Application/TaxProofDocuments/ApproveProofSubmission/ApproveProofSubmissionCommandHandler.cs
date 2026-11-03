using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees.GetEmployeeUserId;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using ERP.Platform.Notifications;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.ApproveProofSubmission;

public class ApproveProofSubmissionCommandHandler : IRequestHandler<ApproveProofSubmissionCommand>
{
    private readonly IEmployeeProofSubmissionRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notifications;
    private readonly ISender _sender;

    public ApproveProofSubmissionCommandHandler(
        IEmployeeProofSubmissionRepository repository,
        ICurrentUserContext currentUserContext,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        INotificationService notifications,
        ISender sender)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _notifications = notifications;
        _sender = sender;
    }

    public async Task Handle(ApproveProofSubmissionCommand request, CancellationToken cancellationToken)
    {
        var submission = await _repository.GetByEmployeeAndYear(request.EmployeeId, request.FinancialYearStartYear, cancellationToken)
            ?? throw new DomainException("No proof submission found for this employee.");

        if (submission.Status != ProofSubmissionStatus.Submitted)
            throw new DomainException("Only submitted proof submissions can be approved.");

        submission.Approve(_currentUserContext.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Notify the employee — best-effort; missing user link must not roll back the approval
        var userId = await _sender.Send(new GetEmployeeUserIdQuery(request.EmployeeId), cancellationToken);
        if (userId is not null)
        {
            await _notifications.Create(
                _tenantContext.TenantId,
                userId.Value,
                "Proof documents approved",
                "Your investment proof documents have been reviewed and approved. Your tax will be recalculated accordingly.",
                "/ess/my-tax-declaration",
                NotificationCategory.ProofDocumentReviewDecision,
                cancellationToken);
        }
    }
}
