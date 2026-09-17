using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.DeleteReceipt;

public class DeleteReimbursementReceiptCommandHandler : IRequestHandler<DeleteReimbursementReceiptCommand>
{
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly IReimbursementReceiptRepository _receiptRepository;
    private readonly IReimbursementReceiptStorage _storage;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteReimbursementReceiptCommandHandler(
        IReimbursementClaimRepository claimRepository,
        IReimbursementReceiptRepository receiptRepository,
        IReimbursementReceiptStorage storage,
        IUnitOfWork unitOfWork)
    {
        _claimRepository = claimRepository;
        _receiptRepository = receiptRepository;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteReimbursementReceiptCommand request, CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.GetById(request.ClaimId, cancellationToken)
            ?? throw new DomainException("Claim not found.");

        if (claim.Status != ReimbursementStatus.Pending)
            throw new DomainException("Receipts can only be removed from a pending claim.");

        var receipt = await _receiptRepository.GetById(request.ReceiptId, cancellationToken);
        if (receipt is null || receipt.ClaimId != request.ClaimId)
            throw new DomainException("Receipt not found.");

        await _receiptRepository.Remove(receipt, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _storage.Delete(receipt.StorageKey, cancellationToken);
    }
}
