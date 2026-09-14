using ERP.Modules.Benefits.Domain.EsiProfiles;
using ERP.Modules.Benefits.Infrastructure;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class EsiCalculationServiceTests
{
    [Fact]
    public async Task Calculate_WithNoProfile_ReturnsZero()
    {
        var service = new EsiCalculationService(new FakeEsiProfileRepository());

        var result = await service.Calculate(Guid.NewGuid(), 18000m, CancellationToken.None);

        Assert.Equal(0m, result.EmployeeContribution);
        Assert.Equal(0m, result.EmployerContribution);
    }

    [Fact]
    public async Task Calculate_WithOptedOutProfile_ReturnsZero()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakeEsiProfileRepository();
        var profile = EmployeeEsiProfile.Enrol(Guid.NewGuid(), employeeId, "1234567890123456", new DateOnly(2026, 1, 1));
        profile.OptOut(new DateOnly(2026, 6, 30));
        repository.Seed(employeeId, profile);
        var service = new EsiCalculationService(repository);

        var result = await service.Calculate(employeeId, 18000m, CancellationToken.None);

        Assert.Equal(0m, result.EmployeeContribution);
    }

    [Fact]
    public async Task Calculate_BelowWageCeiling_ComputesEmployeeAndEmployerContributions()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakeEsiProfileRepository();
        repository.Seed(employeeId, EmployeeEsiProfile.Enrol(Guid.NewGuid(), employeeId, "1234567890123456", new DateOnly(2026, 1, 1)));
        var service = new EsiCalculationService(repository);

        // 18000 * 0.75% = 135.00 employee; 18000 * 3.25% = 585.00 employer.
        var result = await service.Calculate(employeeId, grossWage: 18000m, CancellationToken.None);

        Assert.Equal(18000m, result.EsiWage);
        Assert.Equal(135.00m, result.EmployeeContribution);
        Assert.Equal(585.00m, result.EmployerContribution);
    }

    [Fact]
    public async Task Calculate_AboveWageCeiling_ReturnsZero_NotJustCapped()
    {
        // Unlike PF (which caps the wage base but still contributes), crossing the
        // ESI ceiling zeroes the contribution entirely — real ESI law, not a
        // simplification (see EsiCalculationService's own comment).
        var employeeId = Guid.NewGuid();
        var repository = new FakeEsiProfileRepository();
        repository.Seed(employeeId, EmployeeEsiProfile.Enrol(Guid.NewGuid(), employeeId, "1234567890123456", new DateOnly(2026, 1, 1)));
        var service = new EsiCalculationService(repository);

        var result = await service.Calculate(employeeId, grossWage: 25000m, CancellationToken.None);

        Assert.Equal(0m, result.EsiWage);
        Assert.Equal(0m, result.EmployeeContribution);
        Assert.Equal(0m, result.EmployerContribution);
    }

    [Fact]
    public async Task Calculate_ExactlyAtWageCeiling_StillContributes()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakeEsiProfileRepository();
        repository.Seed(employeeId, EmployeeEsiProfile.Enrol(Guid.NewGuid(), employeeId, "1234567890123456", new DateOnly(2026, 1, 1)));
        var service = new EsiCalculationService(repository);

        var result = await service.Calculate(employeeId, grossWage: 21000m, CancellationToken.None);

        Assert.Equal(157.50m, result.EmployeeContribution); // 21000 * 0.75%
        Assert.Equal(682.50m, result.EmployerContribution); // 21000 * 3.25%
    }
}
