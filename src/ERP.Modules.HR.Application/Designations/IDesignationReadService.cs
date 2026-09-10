namespace ERP.Modules.HR.Application.Designations;

public interface IDesignationReadService
{
    Task<IReadOnlyList<DesignationDto>> GetAll(CancellationToken cancellationToken);
}
