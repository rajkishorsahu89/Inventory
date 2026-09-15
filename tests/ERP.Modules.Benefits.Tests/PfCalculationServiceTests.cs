using ERP.Modules.Benefits.Domain.PfProfiles;
using ERP.Modules.Benefits.Infrastructure;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class PfCalculationServiceTests
{
    [Fact]
    public async Task Calculate_WithNoProfile_ReturnsZero()
    {
        var service = new PfCalculationService(new FakePfProfileRepository());

        var result = await service.Calculate(Guid.NewGuid(), 20000m, CancellationToken.None);

        Assert.Equal(0m, result.EmployeeContribution);
        Assert.Equal(0m, result.EmployerContribution);
    }

    [Fact]
    public async Task Calculate_WithOptedOutProfile_ReturnsZero()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        var profile = EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", true, 0m, new DateOnly(2026, 1, 1));
        profile.OptOut(new DateOnly(2026, 6, 30));
        repository.Seed(employeeId, profile);
        var service = new PfCalculationService(repository);

        var result = await service.Calculate(employeeId, 20000m, CancellationToken.None);

        Assert.Equal(0m, result.EmployeeContribution);
    }

    [Fact]
    public async Task Calculate_BelowWageCeiling_WithPension_SplitsEmployerBetweenEpsAndEpf()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        repository.Seed(employeeId, EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", pensionApplicable: true, 0m, new DateOnly(2026, 1, 1)));
        var service = new PfCalculationService(repository);

        var result = await service.Calculate(employeeId, basicWage: 10000m, CancellationToken.None);

        Assert.Equal(10000m, result.PfWage);
        Assert.Equal(1200m, result.EmployeeContribution);   // 12% of 10000
        Assert.Equal(833.00m, result.PensionContribution);  // 8.33% of 10000
        Assert.Equal(367.00m, result.EmployerContribution); // remaining employer EPF share
    }

    [Fact]
    public async Task Calculate_AboveWageCeiling_CapsPfWageAt15000()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        repository.Seed(employeeId, EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", pensionApplicable: true, 0m, new DateOnly(2026, 1, 1)));
        var service = new PfCalculationService(repository);

        var result = await service.Calculate(employeeId, basicWage: 20000m, CancellationToken.None);

        Assert.Equal(15000m, result.PfWage);
        Assert.Equal(1800m, result.EmployeeContribution);
        Assert.Equal(1249.50m, result.PensionContribution);
        Assert.Equal(550.50m, result.EmployerContribution);
    }

    [Fact]
    public async Task Calculate_WithoutPension_AllEmployerContributionIsEpf()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        repository.Seed(employeeId, EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", pensionApplicable: false, 0m, new DateOnly(2026, 1, 1)));
        var service = new PfCalculationService(repository);

        var result = await service.Calculate(employeeId, basicWage: 10000m, CancellationToken.None);

        Assert.Equal(0m, result.PensionContribution);
        Assert.Equal(1200m, result.EmployerContribution);
    }

    [Fact]
    public async Task Calculate_WithVoluntaryPf_AddsToEmployeeContribution()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        repository.Seed(employeeId, EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", true, voluntaryPfPercentage: 5m, new DateOnly(2026, 1, 1)));
        var service = new PfCalculationService(repository);

        var result = await service.Calculate(employeeId, basicWage: 10000m, CancellationToken.None);

        Assert.Equal(1700m, result.EmployeeContribution); // 1200 mandatory + 500 voluntary (5% of 10000)
    }

    [Fact]
    public async Task Calculate_AboveWageCeiling_EdliIsHalfPercentOfCappedPfWage()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        repository.Seed(employeeId, EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", pensionApplicable: true, 0m, new DateOnly(2026, 1, 1)));
        var service = new PfCalculationService(repository);

        var result = await service.Calculate(employeeId, basicWage: 20000m, CancellationToken.None);

        Assert.Equal(15000m, result.PfWage); // capped, not 20000
        Assert.Equal(75.00m, result.EdliContribution); // 0.5% of 15000
    }

    [Fact]
    public async Task Calculate_BelowWageCeiling_EdliIsHalfPercentOfActualPfWage()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        repository.Seed(employeeId, EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", pensionApplicable: true, 0m, new DateOnly(2026, 1, 1)));
        var service = new PfCalculationService(repository);

        var result = await service.Calculate(employeeId, basicWage: 10000m, CancellationToken.None);

        Assert.Equal(50.00m, result.EdliContribution); // 0.5% of 10000
    }
}
