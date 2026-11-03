namespace ERP.Modules.Tax.Application.ProofUploadWindows;

public interface IProofUploadWindowReadService
{
    Task<IReadOnlyList<ProofUploadWindowDto>> GetAll(CancellationToken cancellationToken);
    Task<ProofUploadWindowDto?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken);
}
