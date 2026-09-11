using ERP.Modules.HR.Domain.Recruitment;
using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public class UploadCandidateResumeCommandValidator : AbstractValidator<UploadCandidateResumeCommand>
{
    // Resumes only — narrower than employee documents (no images), since this
    // file is never meant to be anything but a CV.
    public static readonly IReadOnlySet<string> AllowedExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".doc", ".docx" };

    public UploadCandidateResumeCommandValidator()
    {
        RuleFor(x => x.CandidateId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.FileName)
            .Must(name => AllowedExtensions.Contains(Path.GetExtension(name)))
            .WithMessage($"Only {string.Join(", ", AllowedExtensions)} files are allowed.");
        RuleFor(x => x.SizeBytes).GreaterThan(0).LessThanOrEqualTo(Candidate.MaxResumeSizeBytes)
            .WithMessage("Files larger than 10 MB are not allowed.");
    }
}
