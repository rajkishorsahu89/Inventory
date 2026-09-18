using System.Text;

namespace ERP.Modules.HR.Application.Employees.ImportEmployees;

// Header-name-driven, not fixed-column-order — Department/Designation/Branch are
// optional and a person exporting from a spreadsheet won't necessarily keep them
// in the exact order this app happens to expect. Minimal RFC4180-lite quoting
// support (a quoted field can contain a literal comma); no embedded-newline
// support, which is an acceptable limit for admin-uploaded employee rosters.
internal static class EmployeeCsvParser
{
    private static readonly string[] RequiredColumns = ["firstname", "lastname", "email", "dateofjoining"];

    public static (List<(int RowNumber, ImportEmployeeRow Row)> Rows, List<ImportRowError> Errors) Parse(string csvContent)
    {
        var lines = csvContent.Replace("\r\n", "\n").Split('\n').Where(l => l.Trim().Length > 0).ToList();
        var rows = new List<(int, ImportEmployeeRow)>();
        var errors = new List<ImportRowError>();

        if (lines.Count == 0)
            return (rows, errors);

        var headers = SplitLine(lines[0]).Select(h => h.Trim().ToLowerInvariant()).ToList();
        var missing = RequiredColumns.Where(c => !headers.Contains(c)).ToList();
        if (missing.Count > 0)
        {
            errors.Add(new ImportRowError(1, "", $"Missing required column(s): {string.Join(", ", missing)}."));
            return (rows, errors);
        }

        var firstNameIdx = headers.IndexOf("firstname");
        var lastNameIdx = headers.IndexOf("lastname");
        var emailIdx = headers.IndexOf("email");
        var dateIdx = headers.IndexOf("dateofjoining");
        var deptIdx = headers.IndexOf("department");
        var desigIdx = headers.IndexOf("designation");
        var branchIdx = headers.IndexOf("branch");

        for (var i = 1; i < lines.Count; i++)
        {
            var rowNumber = i + 1;
            var fields = SplitLine(lines[i]);

            string? Field(int idx) => idx >= 0 && idx < fields.Count && fields[idx].Trim().Length > 0 ? fields[idx].Trim() : null;

            var email = Field(emailIdx) ?? "";
            var firstName = Field(firstNameIdx);
            var lastName = Field(lastNameIdx);

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email))
            {
                errors.Add(new ImportRowError(rowNumber, email, "FirstName, LastName, and Email are required."));
                continue;
            }

            if (!DateOnly.TryParse(Field(dateIdx), out var dateOfJoining))
            {
                errors.Add(new ImportRowError(rowNumber, email, "Invalid or missing DateOfJoining (expected yyyy-MM-dd)."));
                continue;
            }

            rows.Add((rowNumber, new ImportEmployeeRow(firstName, lastName, email, dateOfJoining, Field(deptIdx), Field(desigIdx), Field(branchIdx))));
        }

        return (rows, errors);
    }

    private static List<string> SplitLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        foreach (var c in line)
        {
            if (c == '"') { inQuotes = !inQuotes; continue; }
            if (c == ',' && !inQuotes) { fields.Add(current.ToString()); current.Clear(); continue; }
            current.Append(c);
        }
        fields.Add(current.ToString());

        return fields;
    }
}
