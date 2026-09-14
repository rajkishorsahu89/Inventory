using ERP.Modules.Benefits.Domain.PfProfiles;

namespace ERP.Modules.Benefits.Tests;

internal class FakePfProfileRepository : IEmployeePfProfileRepository
{
    private readonly Dictionary<Guid, EmployeePfProfile> _profiles = new();

    public void Seed(Guid employeeId, EmployeePfProfile profile) => _profiles[employeeId] = profile;

    public Task<EmployeePfProfile?> GetActiveByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => Task.FromResult(_profiles.GetValueOrDefault(employeeId));

    public Task<IReadOnlyList<EmployeePfProfile>> GetActiveForTenant(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<EmployeePfProfile>>(_profiles.Values.ToList());

    public Task Add(EmployeePfProfile profile, CancellationToken cancellationToken)
    {
        _profiles[profile.EmployeeId] = profile;
        return Task.CompletedTask;
    }
}
