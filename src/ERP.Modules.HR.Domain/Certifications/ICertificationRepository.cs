namespace ERP.Modules.HR.Domain.Certifications;

public interface ICertificationRepository
{
    Task<Certification?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Certification certification, CancellationToken cancellationToken);
    Task Remove(Certification certification, CancellationToken cancellationToken);
}
