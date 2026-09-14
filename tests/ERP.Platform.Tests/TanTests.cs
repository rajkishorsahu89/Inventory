using ERP.BuildingBlocks.Compliance;

namespace ERP.Platform.Tests;

public class TanTests
{
    [Theory]
    [InlineData("ABCD12345E")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValid_WithWellFormedOrAbsentValue_ReturnsTrue(string? value)
        => Assert.True(Tan.IsValid(value));

    [Fact]
    public void IsValid_WithLowercaseWellFormedValue_ReturnsTrue()
        => Assert.True(Tan.IsValid("abcd12345e"));

    [Theory]
    [InlineData("12345ABCDE")]
    [InlineData("ABCD123455")]
    [InlineData("ABC12345DE")]
    public void IsValid_WithMalformedValue_ReturnsFalse(string value)
        => Assert.False(Tan.IsValid(value));

    [Fact]
    public void Normalize_TrimsAndUppercases()
        => Assert.Equal("ABCD12345E", Tan.Normalize("  abcd12345e  "));
}
