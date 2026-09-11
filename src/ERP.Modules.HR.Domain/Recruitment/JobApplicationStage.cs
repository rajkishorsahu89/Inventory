namespace ERP.Modules.HR.Domain.Recruitment;

// Ordinal order matters — JobApplication.AdvanceStage relies on it to reject
// moving stages backward. Hired and Rejected are terminal, reached only via
// JobApplication.Hire()/Reject(), never through AdvanceStage.
public enum JobApplicationStage
{
    Applied,
    Screening,
    Interview,
    Offer,
    Hired,
    Rejected
}
