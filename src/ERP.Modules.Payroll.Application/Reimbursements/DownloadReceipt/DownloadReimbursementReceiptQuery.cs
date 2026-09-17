using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.DownloadReceipt;

public record DownloadReimbursementReceiptQuery(Guid ClaimId, Guid ReceiptId) : IRequest<ReimbursementReceiptDownload?>;

public record ReimbursementReceiptDownload(Stream Content, string FileName, string ContentType);
