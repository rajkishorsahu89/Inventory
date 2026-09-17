using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Infrastructure;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class GratuityCalculationServiceTests
{
    private static readonly DateOnly DateOfJoining = new(2020, 1, 1);

    [Fact]
    public async Task Calculate_ExactlyFiveYears_IsEligible()
    {
        var service = new GratuityCalculationService();

        var result = await service.Calculate(30000m, DateOfJoining, new DateOnly(2025, 1, 1), CancellationToken.None);

        Assert.Equal(5, result.CompletedYears);
        Assert.True(result.Eligible);
    }

    [Fact]
    public async Task Calculate_FourYearsFiveMonths_IsNotEligible()
    {
        var service = new GratuityCalculationService();

        // 4y5m — the trailing partial year is under 6 months, so it doesn't round up.
        var result = await service.Calculate(30000m, DateOfJoining, new DateOnly(2024, 6, 1), CancellationToken.None);

        Assert.Equal(4, result.CompletedYears);
        Assert.False(result.Eligible);
        Assert.Equal(0m, result.Amount);
    }

    [Fact]
    public async Task Calculate_FourYearsSevenMonths_RoundsUpAndBecomesEligible()
    {
        var service = new GratuityCalculationService();

        // 4y7m — exceeds 6 months past the 4-year anniversary, so it rounds up to
        // 5 completed years and crosses the eligibility threshold.
        var result = await service.Calculate(30000m, DateOfJoining, new DateOnly(2024, 8, 1), CancellationToken.None);

        Assert.Equal(5, result.CompletedYears);
        Assert.True(result.Eligible);
    }

    [Fact]
    public async Task Calculate_ExactlySixMonthsPastAnniversary_DoesNotRoundUp()
    {
        var service = new GratuityCalculationService();

        // Exactly 5y6m — the Act says "exceeding six months", not "six months or
        // more", so this stays at 5.
        var result = await service.Calculate(30000m, DateOfJoining, new DateOnly(2025, 7, 1), CancellationToken.None);

        Assert.Equal(5, result.CompletedYears);
    }

    [Fact]
    public async Task Calculate_SevenMonthsPastAnniversary_RoundsUp()
    {
        var service = new GratuityCalculationService();

        var result = await service.Calculate(30000m, DateOfJoining, new DateOnly(2025, 8, 1), CancellationToken.None);

        Assert.Equal(6, result.CompletedYears);
    }

    [Fact]
    public async Task Calculate_ComputesAmountCorrectly()
    {
        var service = new GratuityCalculationService();

        // 30000 * 15/26 * 10 = 173076.923... -> 173076.92
        var result = await service.Calculate(30000m, DateOfJoining, new DateOnly(2030, 1, 1), CancellationToken.None);

        Assert.Equal(10, result.CompletedYears);
        Assert.Equal(173076.92m, result.Amount);
    }

    [Fact]
    public async Task Calculate_ExceedsStatutoryCeiling_IsCapped()
    {
        var service = new GratuityCalculationService();

        // 200000 * 15/26 * 30 = 3,461,538.46 -> capped at 20,00,000.
        var result = await service.Calculate(200000m, DateOfJoining, new DateOnly(2050, 1, 1), CancellationToken.None);

        Assert.Equal(2000000m, result.Amount);
    }

    [Fact]
    public async Task Calculate_AsOfDateBeforeDateOfJoining_ThrowsDomainException()
        => await Assert.ThrowsAsync<DomainException>(
            () => new GratuityCalculationService().Calculate(30000m, DateOfJoining, new DateOnly(2019, 1, 1), CancellationToken.None));

    [Fact]
    public async Task Calculate_AsOfDateEqualToDateOfJoining_ThrowsDomainException()
        => await Assert.ThrowsAsync<DomainException>(
            () => new GratuityCalculationService().Calculate(30000m, DateOfJoining, DateOfJoining, CancellationToken.None));
}
