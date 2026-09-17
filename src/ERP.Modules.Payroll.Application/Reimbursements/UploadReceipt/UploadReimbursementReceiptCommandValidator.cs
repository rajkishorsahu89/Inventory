using ERP.Modules.Payroll.Domain.Reimbursements;
using FluentValidation;

namespace ERP.Modules.Payroll.Application.Reimbursements.UploadReceipt;

public class UploadReimbursementReceiptCommandValidator : AbstractValidator<UploadReimbursementReceiptCommand>
{
    // Allowlist, not a denylist — a receipt is a scan or a photo, so this is
    // tighter than EmployeeDocument's allowlist (no .doc/.docx).
    public static readonly IReadOnlySet<string> AllowedExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png" };

    public UploadReimbursementReceiptCommandValidator()
    {
        RuleFor(x => x.ClaimId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.FileName)
            .Must(name => AllowedExtensions.Contains(Path.GetExtension(name)))
            .WithMessage($"Only {string.Join(", ", AllowedExtensions)} files are allowed.");
        RuleFor(x => x.SizeBytes).GreaterThan(0).LessThanOrEqualTo(ReimbursementReceipt.MaxSizeBytes)
            .WithMessage("Files larger than 10 MB are not allowed.");
    }
}
