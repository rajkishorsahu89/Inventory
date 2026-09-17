using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.UploadReceipt;

// Content is a Stream rather than the ASP.NET Core IFormFile type so Application
// stays free of any web-framework dependency — the controller is the one place
// that knows about multipart form uploads. No EmployeeId param: the controller
// has already proven the caller owns ClaimId before this is ever sent (see
// EssController's reimbursement-claims receipt actions).
public record UploadReimbursementReceiptCommand(
    Guid ClaimId,
    string FileName,
    string ContentType,
    long SizeBytes,
    Stream Content) : IRequest<Guid>;
