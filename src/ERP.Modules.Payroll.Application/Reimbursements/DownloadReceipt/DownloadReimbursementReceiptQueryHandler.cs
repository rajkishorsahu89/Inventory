using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.DownloadReceipt;

public class DownloadReimbursementReceiptQueryHandler : IRequestHandler<DownloadReimbursementReceiptQuery, ReimbursementReceiptDownload?>
{
    private readonly IReimbursementReceiptRepository _receiptRepository;
    private readonly IReimbursementReceiptStorage _storage;

    public DownloadReimbursementReceiptQueryHandler(IReimbursementReceiptRepository receiptRepository, IReimbursementReceiptStorage storage)
    {
        _receiptRepository = receiptRepository;
        _storage = storage;
    }

    public async Task<ReimbursementReceiptDownload?> Handle(DownloadReimbursementReceiptQuery request, CancellationToken cancellationToken)
    {
        var receipt = await _receiptRepository.GetById(request.ReceiptId, cancellationToken);
        if (receipt is null || receipt.ClaimId != request.ClaimId)
            return null;

        var content = await _storage.Open(receipt.StorageKey, cancellationToken);
        return new ReimbursementReceiptDownload(content, receipt.FileName, receipt.ContentType);
    }
}
