using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Application.Employees;

namespace ERP.Modules.HR.Application.Team;

// Resolves "which Employee record am I" for the manager-scoped Team.* handlers —
// shared so "no employee record is linked to your account" (a platform User with
// no matching Employee, e.g. platform staff testing the API, or an org where
// nobody's set up Employee.LinkUser yet) fails the same way everywhere instead of
// being reimplemented per handler.
internal static class CurrentManagerResolver
{
    public static async Task<EmployeeDto> ResolveAsync(
        IEmployeeReadService employeeReadService, Guid userId, CancellationToken cancellationToken)
        => await employeeReadService.GetByUserId(userId, cancellationToken)
            ?? throw new DomainException("No employee record is linked to your account.");
}
