using ERP.BuildingBlocks.Compliance;

namespace ERP.Platform.Tests;

public class PanTests
{
    [Theory]
    [InlineData("ABCDE1234F")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValid_WithWellFormedOrAbsentValue_ReturnsTrue(string? value)
        => Assert.True(Pan.IsValid(value));

    [Fact]
    public void IsValid_WithLowercaseWellFormedValue_ReturnsTrue()
        => Assert.True(Pan.IsValid("abcde1234f"));

    [Theory]
    [InlineData("1234ABCDEF")]
    [InlineData("ABCDE12345")]
    [InlineData("ABCD1234FF")]
    [InlineData("ABCDE1234")]
    public void IsValid_WithMalformedValue_ReturnsFalse(string value)
        => Assert.False(Pan.IsValid(value));

    [Fact]
    public void Normalize_TrimsAndUppercases()
        => Assert.Equal("ABCDE1234F", Pan.Normalize("  abcde1234f  "));
}
