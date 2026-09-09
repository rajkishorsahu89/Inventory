using ERP.Modules.Tax.Application.TaxCalculation;
using Xunit;

namespace ERP.Modules.Tax.Tests;

public class SimplifiedTaxCalculationServiceTests
{
    private readonly SimplifiedTaxCalculationService _service = new();

    [Fact]
    public async Task Calculate_BelowThreshold_ReturnsZero()
    {
        var result = await _service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 20000m, CancellationToken.None);

        Assert.Equal(0m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_AboveThreshold_ChargesFlatRateOnExcess()
    {
        var result = await _service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 35000m, CancellationToken.None);

        Assert.Equal(1000m, result.TaxAmount); // 10% of (35000 - 25000)
    }

    [Fact]
    public async Task Calculate_ExactlyAtThreshold_ReturnsZero()
    {
        var result = await _service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 25000m, CancellationToken.None);

        Assert.Equal(0m, result.TaxAmount);
    }
}
