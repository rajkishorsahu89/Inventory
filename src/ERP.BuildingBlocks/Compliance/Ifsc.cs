using System.Text.RegularExpressions;

namespace ERP.BuildingBlocks.Compliance;

// Indian bank IFSC (Indian Financial System Code) format validation — used by
// Employee.BankIfscCode for the salary bank transfer file. Same shape as Pan:
// a static validator, not a value object, empty/null always valid (presence is a
// separate concern from well-formedness).
public static class Ifsc
{
    private static readonly Regex Pattern = new("^[A-Z]{4}0[A-Z0-9]{6}$", RegexOptions.Compiled);

    public static bool IsValid(string? value)
        => string.IsNullOrWhiteSpace(value) || Pattern.IsMatch(Normalize(value));

    public static string Normalize(string value) => value.Trim().ToUpperInvariant();
}
