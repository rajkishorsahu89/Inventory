namespace ERP.Modules.Benefits.Application;

// See ERP.Modules.HR.Application.IUnitOfWork for why this is module-specific rather
// than a shared BuildingBlocks interface.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
