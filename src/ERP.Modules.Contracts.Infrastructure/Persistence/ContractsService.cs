using ERP.Modules.Contracts.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Contracts.Infrastructure.Persistence;

public class ContractsService : IContractsService
{
    private readonly ContractsDbContext _db;

    public ContractsService(ContractsDbContext db) => _db = db;

    public async Task<IReadOnlyList<ContractSummaryDto>> GetAll(CancellationToken ct)
    {
        var rows = await _db.Contracts.AsNoTracking()
            .OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return rows.Select(ToSummary).ToList();
    }

    public async Task<ContractDto?> GetById(Guid id, CancellationToken ct)
    {
        var c = await _db.Contracts.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        return c is null ? null : ToDto(c);
    }

    public async Task<Guid> Create(Guid tenantId, CreateContractRequest request, CancellationToken ct)
    {
        var year = DateTime.UtcNow.Year;
        var seq = await _db.Contracts.CountAsync(x => x.CreatedAt.Year == year, ct) + 1;
        var contract = new Contract
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ContractNumber = $"CON-{year}-{seq:D4}",
            Title = request.Title,
            PartyType = request.PartyType,
            PartyId = request.PartyId,
            PartyName = request.PartyName,
            ContractType = request.ContractType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Value = request.Value,
            Status = "Draft",
            RenewalAlertDays = request.RenewalAlertDays,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow,
            Lines = request.Lines.Select(l => new ContractLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Description = l.Description,
                Qty = l.Qty,
                UnitPrice = l.UnitPrice,
            }).ToList()
        };
        _db.Contracts.Add(contract);
        await _db.SaveChangesAsync(ct);
        return contract.Id;
    }

    public async Task Update(Guid id, UpdateContractRequest request, CancellationToken ct)
    {
        var contract = await _db.Contracts.Include(c => c.Lines)
            .SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new InvalidOperationException("Contract not found.");
        contract.Title = request.Title;
        contract.PartyType = request.PartyType;
        contract.PartyId = request.PartyId;
        contract.PartyName = request.PartyName;
        contract.ContractType = request.ContractType;
        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        contract.Value = request.Value;
        contract.RenewalAlertDays = request.RenewalAlertDays;
        contract.Notes = request.Notes;
        _db.ContractLines.RemoveRange(contract.Lines);
        contract.Lines = request.Lines.Select(l => new ContractLine
        {
            Id = Guid.NewGuid(),
            TenantId = contract.TenantId,
            ContractId = contract.Id,
            Description = l.Description,
            Qty = l.Qty,
            UnitPrice = l.UnitPrice,
        }).ToList();
        await _db.SaveChangesAsync(ct);
    }

    public async Task Sign(Guid id, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        contract.Status = "Active";
        await _db.SaveChangesAsync(ct);
    }

    public async Task Terminate(Guid id, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        contract.Status = "Terminated";
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        _db.Contracts.Remove(contract);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ContractSummaryDto>> GetDueForRenewal(int withinDays, CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.AddDays(withinDays);
        var rows = await _db.Contracts.AsNoTracking()
            .Where(c => c.Status == "Active" && c.EndDate != null && c.EndDate <= cutoff)
            .OrderBy(c => c.EndDate)
            .ToListAsync(ct);
        return rows.Select(ToSummary).ToList();
    }

    private static ContractSummaryDto ToSummary(Contract c) => new(
        c.Id, c.ContractNumber, c.Title, c.PartyType, c.PartyName,
        c.ContractType, c.StartDate, c.EndDate, c.Value, c.Status, c.CreatedAt);

    private static ContractDto ToDto(Contract c) => new(
        c.Id, c.ContractNumber, c.Title, c.PartyType, c.PartyId, c.PartyName,
        c.ContractType, c.StartDate, c.EndDate, c.Value, c.Status,
        c.RenewalAlertDays, c.Notes, c.CreatedAt,
        c.Lines.Select(l => new ContractLineDto(l.Id, l.Description, l.Qty, l.UnitPrice, l.Amount)).ToList());
}
