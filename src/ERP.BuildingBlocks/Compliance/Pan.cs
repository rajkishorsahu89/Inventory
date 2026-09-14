using System.Text.RegularExpressions;

namespace ERP.BuildingBlocks.Compliance;

// Indian Income Tax PAN (Permanent Account Number) format validation — used by both
// HR (Employee.Pan) and Platform (Organisation.Pan) for statutory compliance
// exports (Form 16, Form 24Q). A static validator, not a value-object/EF-conversion
// type — this codebase has no value-object precedent to build on, and both modules
// need identical validation with neither depending on the other, so BuildingBlocks
// is the only shared home. Empty/null is always valid here — "is this PAN present"
// is a separate concern from "if present, is it well-formed."
public static class Pan
{
    private static readonly Regex Pattern = new("^[A-Z]{5}[0-9]{4}[A-Z]$", RegexOptions.Compiled);

    public static bool IsValid(string? value)
        => string.IsNullOrWhiteSpace(value) || Pattern.IsMatch(Normalize(value));

    public static string Normalize(string value) => value.Trim().ToUpperInvariant();
}
