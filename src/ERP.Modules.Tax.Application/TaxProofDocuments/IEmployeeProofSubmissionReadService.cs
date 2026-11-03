namespace ERP.Modules.Tax.Application.TaxProofDocuments;

public interface IEmployeeProofSubmissionReadService
{
    Task<EmployeeProofSubmissionDto?> GetByEmployeeAndYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeProofSubmissionDto>> GetAllForYear(int financialYearStartYear, CancellationToken cancellationToken);
}
