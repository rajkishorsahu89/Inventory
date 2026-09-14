using System.Text.RegularExpressions;

namespace ERP.BuildingBlocks.Compliance;

// Indian Income Tax TAN (Tax Deduction and Collection Account Number) format
// validation — the deductor identifier mandatory on Form 16/24Q. Same static-
// validator shape as Pan.cs, for the same reasons (shared by HR/Platform, no
// value-object precedent in this codebase). Empty/null is always valid — presence
// is a separate concern from well-formedness.
public static class Tan
{
    private static readonly Regex Pattern = new("^[A-Z]{4}[0-9]{5}[A-Z]$", RegexOptions.Compiled);

    public static bool IsValid(string? value)
        => string.IsNullOrWhiteSpace(value) || Pattern.IsMatch(Normalize(value));

    public static string Normalize(string value) => value.Trim().ToUpperInvariant();
}
