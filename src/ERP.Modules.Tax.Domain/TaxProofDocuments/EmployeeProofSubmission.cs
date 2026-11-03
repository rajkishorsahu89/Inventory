namespace ERP.Modules.Tax.Domain.TaxProofDocuments;

public enum ProofSubmissionStatus { Draft, Submitted, Approved, ResubmissionRequired }

public class EmployeeProofSubmission
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public int FinancialYearStartYear { get; private set; }
    public ProofSubmissionStatus Status { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewNotes { get; private set; }

    private EmployeeProofSubmission() { }

    public static EmployeeProofSubmission CreateDraft(Guid tenantId, Guid employeeId, int financialYearStartYear)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FinancialYearStartYear = financialYearStartYear,
            Status = ProofSubmissionStatus.Draft,
            UpdatedAt = DateTime.UtcNow,
        };

    public void SaveDraft()
    {
        Status = ProofSubmissionStatus.Draft;
        SubmittedAt = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Submit()
    {
        Status = ProofSubmissionStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Approve(Guid reviewedByUserId)
    {
        Status = ProofSubmissionStatus.Approved;
        ReviewedByUserId = reviewedByUserId;
        ReviewedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RequestResubmission(Guid reviewedByUserId, string? notes)
    {
        Status = ProofSubmissionStatus.ResubmissionRequired;
        ReviewedByUserId = reviewedByUserId;
        ReviewedAt = DateTime.UtcNow;
        ReviewNotes = notes;
        UpdatedAt = DateTime.UtcNow;
    }
}
