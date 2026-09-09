namespace ERP.Modules.HR.Application;

// Deliberately module-specific, not shared from BuildingBlocks. A single shared
// IUnitOfWork interface across modules is a real footgun once more than one
// DbContext exists in the same DI container: ASP.NET Core DI resolves the *last*
// registration for any shared interface, so every module after the first would
// silently receive another module's UnitOfWork (wrapping the wrong DbContext) —
// changes get tracked correctly but saved nowhere, no exception, no warning. Each
// module owns its own IUnitOfWork type so there is nothing to collide.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
