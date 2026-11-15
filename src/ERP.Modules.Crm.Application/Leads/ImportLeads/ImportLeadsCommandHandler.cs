using System.Text;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.ImportLeads;

public class ImportLeadsCommandHandler : IRequestHandler<ImportLeadsCommand, ImportLeadsResult>
{
    private readonly ILeadRepository _repo;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserContext _user;
    private readonly IUnitOfWork _uow;

    public ImportLeadsCommandHandler(ILeadRepository repo, ITenantContext tenant, ICurrentUserContext user, IUnitOfWork uow)
    {
        _repo = repo;
        _tenant = tenant;
        _user = user;
        _uow = uow;
    }

    public async Task<ImportLeadsResult> Handle(ImportLeadsCommand request, CancellationToken ct)
    {
        var lines = Encoding.UTF8.GetString(request.CsvBytes)
            .ReplaceLineEndings("\n")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        if (lines.Length < 2)
            return new ImportLeadsResult(0, 0, 0, ["CSV must have a header row and at least one data row."]);

        var headers = ParseCsvLine(lines[0]);
        var idx = BuildColumnIndex(headers);

        var errors = new List<string>();
        var imported = 0;
        var skipped = 0;

        for (var i = 1; i < lines.Length; i++)
        {
            var row = ParseCsvLine(lines[i]);
            if (row.All(string.IsNullOrWhiteSpace)) continue;

            var firstName = Get(row, idx, "firstname", "first_name", "first name");
            var lastName  = Get(row, idx, "lastname",  "last_name",  "last name");
            var email     = Get(row, idx, "email");
            var phone     = Get(row, idx, "phone", "mobile", "phone number");
            var company   = Get(row, idx, "company", "company name", "organisation", "organization") ?? "";

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email))
            {
                errors.Add($"Row {i + 1}: first name, last name and email are required — skipped.");
                skipped++;
                continue;
            }

            try
            {
                var lead = Lead.Create(_tenant.TenantId, firstName, lastName, company, email, phone, LeadSource.Other, _user.UserId);
                await _repo.Add(lead, ct);
                imported++;
            }
            catch (Exception ex)
            {
                errors.Add($"Row {i + 1} ({email}): {ex.Message}");
                skipped++;
            }
        }

        if (imported > 0)
            await _uow.SaveChangesAsync(ct);

        return new ImportLeadsResult(imported, skipped, lines.Length - 1, errors);
    }

    private static Dictionary<string, int> BuildColumnIndex(string[] headers)
    {
        var idx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Length; i++)
            idx[headers[i].Trim().ToLowerInvariant()] = i;
        return idx;
    }

    private static string? Get(string[] row, Dictionary<string, int> idx, params string[] keys)
    {
        foreach (var key in keys)
            if (idx.TryGetValue(key, out var i) && i < row.Length && !string.IsNullOrWhiteSpace(row[i]))
                return row[i].Trim();
        return null;
    }

    private static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes) { fields.Add(current.ToString()); current.Clear(); }
            else current.Append(c);
        }
        fields.Add(current.ToString());
        return [.. fields];
    }
}
