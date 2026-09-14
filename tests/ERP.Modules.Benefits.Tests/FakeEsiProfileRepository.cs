using ERP.Modules.Benefits.Domain.EsiProfiles;

namespace ERP.Modules.Benefits.Tests;

internal class FakeEsiProfileRepository : IEmployeeEsiProfileRepository
{
    private readonly Dictionary<Guid, EmployeeEsiProfile> _profiles = new();

    public void Seed(Guid employeeId, EmployeeEsiProfile profile) => _profiles[employeeId] = profile;

    public Task<EmployeeEsiProfile?> GetActiveByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => Task.FromResult(_profiles.GetValueOrDefault(employeeId));

    public Task<IReadOnlyList<EmployeeEsiProfile>> GetActiveForTenant(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<EmployeeEsiProfile>>(_profiles.Values.ToList());

    public Task Add(EmployeeEsiProfile profile, CancellationToken cancellationToken)
    {
        _profiles[profile.EmployeeId] = profile;
        return Task.CompletedTask;
    }
}
