using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.DeleteReceipt;

public record DeleteReimbursementReceiptCommand(Guid ClaimId, Guid ReceiptId) : IRequest;
