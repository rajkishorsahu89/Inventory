namespace ERP.Modules.Tax.Domain.ProofUploadWindows;

public interface IProofUploadWindowRepository
{
    Task<ProofUploadWindow?> GetById(Guid id, CancellationToken cancellationToken);
    Task<ProofUploadWindow?> GetActiveForFinancialYear(int financialYearStartYear, CancellationToken cancellationToken);
    Task Add(ProofUploadWindow window, CancellationToken cancellationToken);
}
