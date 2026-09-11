using ERP.Modules.HR.Domain.Employees.Documents;
using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.Documents;

public class UploadEmployeeDocumentCommandValidator : AbstractValidator<UploadEmployeeDocumentCommand>
{
    // Allowlist, not a denylist — an unrecognised extension is rejected rather than
    // merely warned about, since this file ends up served back out via download.
    public static readonly IReadOnlySet<string> AllowedExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx" };

    public UploadEmployeeDocumentCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.FileName)
            .Must(name => AllowedExtensions.Contains(Path.GetExtension(name)))
            .WithMessage($"Only {string.Join(", ", AllowedExtensions)} files are allowed.");
        RuleFor(x => x.SizeBytes).GreaterThan(0).LessThanOrEqualTo(EmployeeDocument.MaxSizeBytes)
            .WithMessage("Files larger than 10 MB are not allowed.");
        RuleFor(x => x.Category).IsEnumName(typeof(EmployeeDocumentCategory), caseSensitive: false);
    }
}
