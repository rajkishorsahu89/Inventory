namespace ERP.Modules.HR.Application.Certifications;

public interface ICertificationReadService
{
    Task<IReadOnlyList<CertificationDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    // Expiring within the given number of days from today (inclusive), already
    // expired ones included too — HR needs to see both "about to lapse" and
    // "already lapsed and nobody's renewed it".
    Task<IReadOnlyList<ExpiringCertificationDto>> GetExpiring(int withinDays, CancellationToken cancellationToken);
}
