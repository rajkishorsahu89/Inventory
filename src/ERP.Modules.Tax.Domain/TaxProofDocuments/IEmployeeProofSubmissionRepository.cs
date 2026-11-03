namespace ERP.Modules.Tax.Domain.TaxProofDocuments;

public interface IEmployeeProofSubmissionRepository
{
    Task<EmployeeProofSubmission?> GetByEmployeeAndYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);
    void Add(EmployeeProofSubmission submission);
}
