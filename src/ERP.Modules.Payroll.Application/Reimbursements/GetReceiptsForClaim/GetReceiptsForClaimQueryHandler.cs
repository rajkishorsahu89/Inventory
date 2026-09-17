using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetReceiptsForClaim;

public class GetReceiptsForClaimQueryHandler : IRequestHandler<GetReceiptsForClaimQuery, IReadOnlyList<ReimbursementReceiptDto>>
{
    private readonly IReimbursementReceiptRepository _receiptRepository;

    public GetReceiptsForClaimQueryHandler(IReimbursementReceiptRepository receiptRepository)
    {
        _receiptRepository = receiptRepository;
    }

    public async Task<IReadOnlyList<ReimbursementReceiptDto>> Handle(GetReceiptsForClaimQuery request, CancellationToken cancellationToken)
    {
        var receipts = await _receiptRepository.GetByClaimId(request.ClaimId, cancellationToken);
        return receipts
            .Select(r => new ReimbursementReceiptDto(r.Id, r.FileName, r.ContentType, r.SizeBytes, r.UploadedAt))
            .ToList();
    }
}
