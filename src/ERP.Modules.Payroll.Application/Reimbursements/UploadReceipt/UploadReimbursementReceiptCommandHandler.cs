using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.UploadReceipt;

public class UploadReimbursementReceiptCommandHandler : IRequestHandler<UploadReimbursementReceiptCommand, Guid>
{
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly IReimbursementReceiptRepository _receiptRepository;
    private readonly IReimbursementReceiptStorage _storage;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UploadReimbursementReceiptCommandHandler(
        IReimbursementClaimRepository claimRepository,
        IReimbursementReceiptRepository receiptRepository,
        IReimbursementReceiptStorage storage,
        ITenantContext tenantContext,
        ICurrentUserContext currentUser,
        IUnitOfWork unitOfWork)
    {
        _claimRepository = claimRepository;
        _receiptRepository = receiptRepository;
        _storage = storage;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(UploadReimbursementReceiptCommand request, CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.GetById(request.ClaimId, cancellationToken)
            ?? throw new DomainException("Claim not found.");

        if (claim.Status != ReimbursementStatus.Pending)
            throw new DomainException("Receipts can only be added to a pending claim.");

        var extension = Path.GetExtension(request.FileName);
        var storageKey = await _storage.Save(
            _tenantContext.TenantId, request.ClaimId, extension, request.Content, cancellationToken);

        var receipt = ReimbursementReceipt.Upload(
            _tenantContext.TenantId,
            request.ClaimId,
            request.FileName,
            request.ContentType,
            request.SizeBytes,
            storageKey,
            _currentUser.UserId);

        await _receiptRepository.Add(receipt, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return receipt.Id;
    }
}
