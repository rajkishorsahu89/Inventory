using ERP.Modules.Contracts.Application;
using ERP.Platform.Organisations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Contracts.Infrastructure.Persistence;

public class ContractsService : IContractsService
{
    private readonly ContractsDbContext _db;
    private readonly IOrganisationProfileService _orgProfile;

    public ContractsService(ContractsDbContext db, IOrganisationProfileService orgProfile)
    {
        _db = db;
        _orgProfile = orgProfile;
    }

    public async Task<IReadOnlyList<ContractSummaryDto>> GetAll(CancellationToken ct)
    {
        var rows = await _db.Contracts.AsNoTracking()
            .OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return rows.Select(ToSummary).ToList();
    }

    public async Task<IReadOnlyList<ContractSummaryDto>> GetByPartyName(Guid tenantId, string partyName, CancellationToken ct)
    {
        var rows = await _db.Contracts.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.PartyName.Contains(partyName))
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
        LogEvent(tenantId, contract.Id, "Created", $"Contract {contract.ContractNumber} created as Draft.");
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

    public async Task Sign(Guid id, SignContractRequest request, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        contract.Status = "Active";
        contract.SignatureType = request.SignatureType;
        contract.SignatureName = request.SignatureName;
        contract.SignatureData = request.SignatureData;
        contract.SignedAt = DateTime.UtcNow;
        LogEvent(contract.TenantId, contract.Id, "SignedByOrg",
            $"Signed by organisation ({request.SignatureType}).", request.SignatureName);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Terminate(Guid id, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        contract.Status = "Terminated";
        LogEvent(contract.TenantId, contract.Id, "Terminated", "Contract terminated.");
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        _db.Contracts.Remove(contract);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SaveAttachmentState(Guid id, bool hasCustomPdf, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        contract.HasCustomPdf = hasCustomPdf;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Guid> Renew(Guid id, CancellationToken ct)
    {
        var src = await _db.Contracts.AsNoTracking().Include(c => c.Lines)
            .SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new InvalidOperationException("Contract not found.");

        var newStart = src.EndDate?.AddDays(1) ?? DateTime.UtcNow.Date;
        DateTime? newEnd = null;
        if (src.EndDate.HasValue && src.StartDate < src.EndDate.Value)
        {
            var duration = src.EndDate.Value - src.StartDate;
            newEnd = newStart.AddDays(duration.TotalDays);
        }

        var year = DateTime.UtcNow.Year;
        var seq = await _db.Contracts.CountAsync(x => x.CreatedAt.Year == year, ct) + 1;
        var newNumber = $"CON-{year}-{seq:D4}";

        var renewed = new Contract
        {
            Id = Guid.NewGuid(),
            TenantId = src.TenantId,
            ContractNumber = newNumber,
            Title = src.Title,
            PartyType = src.PartyType,
            PartyId = src.PartyId,
            PartyName = src.PartyName,
            ContractType = src.ContractType,
            StartDate = newStart,
            EndDate = newEnd,
            Value = src.Value,
            Status = "Draft",
            RenewalAlertDays = src.RenewalAlertDays,
            Notes = src.Notes,
            CreatedAt = DateTime.UtcNow,
            RenewedFromId = src.Id,
            Lines = src.Lines.Select(l => new ContractLine
            {
                Id = Guid.NewGuid(),
                TenantId = src.TenantId,
                Description = l.Description,
                Qty = l.Qty,
                UnitPrice = l.UnitPrice,
            }).ToList()
        };
        _db.Contracts.Add(renewed);
        // log on both the original and the new contract
        LogEvent(src.TenantId, src.Id, "Renewed", $"Contract renewed as {newNumber}.");
        LogEvent(src.TenantId, renewed.Id, "Created", $"Renewal of {src.ContractNumber}.");
        await _db.SaveChangesAsync(ct);
        return renewed.Id;
    }

    public async Task<IReadOnlyList<ContractHistoryDto>> GetHistory(Guid contractId, CancellationToken ct)
    {
        var rows = await _db.ContractHistory.AsNoTracking()
            .Where(h => h.ContractId == contractId)
            .OrderBy(h => h.OccurredAt)
            .ToListAsync(ct);
        return rows.Select(h => new ContractHistoryDto(h.Id, h.EventType, h.Description, h.Actor, h.OccurredAt)).ToList();
    }

    private void LogEvent(Guid tenantId, Guid contractId, string eventType, string description, string? actor = null)
    {
        _db.ContractHistory.Add(new ContractHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ContractId = contractId,
            EventType = eventType,
            Description = description,
            Actor = actor,
            OccurredAt = DateTime.UtcNow,
        });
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
        c.ContractType, c.StartDate, c.EndDate, c.Value, c.Status, c.CreatedAt,
        c.SignatureType != null, c.PartySignatureType != null, c.HasCustomPdf);

    public async Task<string> CreateSigningToken(Guid contractId, string orgName, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([contractId], ct)
            ?? throw new InvalidOperationException("Contract not found.");
        var token = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        _db.ContractSigningTokens.Add(new ContractSigningToken
        {
            Id = Guid.NewGuid(),
            TenantId = contract.TenantId,
            ContractId = contractId,
            Token = token,
            OrgName = orgName,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
        });
        contract.Status = "PendingSignature";
        await _db.SaveChangesAsync(ct);
        return token;
    }

    public async Task<ContractPublicDto?> GetBySigningToken(string token, CancellationToken ct)
    {
        var sigToken = await _db.ContractSigningTokens.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Token == token, ct);
        if (sigToken is null) return null;
        var contract = await _db.Contracts.AsNoTracking().IgnoreQueryFilters()
            .Include(c => c.Lines)
            .SingleOrDefaultAsync(c => c.Id == sigToken.ContractId, ct);
        if (contract is null) return null;
        var orgProfile = await _orgProfile.Get(contract.TenantId, ct);
        return ToPublicDto(contract, sigToken, orgProfile?.LogoUrl);
    }

    public async Task<bool> SignByToken(string token, SignContractRequest request, CancellationToken ct)
    {
        var sigToken = await _db.ContractSigningTokens
            .SingleOrDefaultAsync(t => t.Token == token, ct);
        if (sigToken is null || sigToken.UsedAt.HasValue || sigToken.ExpiresAt < DateTime.UtcNow)
            return false;
        var contract = await _db.Contracts.IgnoreQueryFilters()
            .SingleOrDefaultAsync(c => c.Id == sigToken.ContractId, ct);
        if (contract is null) return false;
        contract.PartySignatureType = request.SignatureType;
        contract.PartySignatureName = request.SignatureName;
        contract.PartySignatureData = request.SignatureData;
        contract.PartySignedAt = DateTime.UtcNow;
        contract.Status = "Active";
        sigToken.UsedAt = DateTime.UtcNow;
        LogEvent(contract.TenantId, contract.Id, "SignedByParty",
            $"Signed by party ({request.SignatureType}).", request.SignatureName);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private static ContractDto ToDto(Contract c) => new(
        c.Id, c.ContractNumber, c.Title, c.PartyType, c.PartyId, c.PartyName,
        c.ContractType, c.StartDate, c.EndDate, c.Value, c.Status,
        c.RenewalAlertDays, c.Notes, c.CreatedAt,
        c.Lines.Select(l => new ContractLineDto(l.Id, l.Description, l.Qty, l.UnitPrice, l.Amount)).ToList(),
        c.SignatureType, c.SignatureName, c.SignatureData, c.SignedAt,
        c.PartySignatureType, c.PartySignatureName, c.PartySignatureData, c.PartySignedAt,
        c.HasCustomPdf);

    private static ContractPublicDto ToPublicDto(Contract c, ContractSigningToken tok, string? orgLogoUrl = null) => new(
        c.ContractNumber, c.Title, tok.OrgName, orgLogoUrl, c.PartyName, c.PartyType,
        c.ContractType, c.StartDate, c.EndDate, c.Value, c.Status,
        c.Notes,
        c.Lines.Select(l => new ContractLineDto(l.Id, l.Description, l.Qty, l.UnitPrice, l.Amount)).ToList(),
        c.SignatureType, c.SignatureName, c.SignatureData, c.SignedAt,
        tok.ExpiresAt < DateTime.UtcNow,
        tok.UsedAt.HasValue,
        c.Id, c.HasCustomPdf);

    // ── Templates ─────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ContractTemplateDto>> GetAllTemplates(CancellationToken ct)
    {
        var list = await _db.ContractTemplates.AsNoTracking()
            .Include(t => t.Lines).OrderBy(t => t.Name).ToListAsync(ct);
        return list.Select(ToTemplateDto).ToList();
    }

    public async Task<ContractTemplateDto?> GetTemplateById(Guid id, CancellationToken ct)
    {
        var t = await _db.ContractTemplates.AsNoTracking()
            .Include(t => t.Lines).SingleOrDefaultAsync(t => t.Id == id, ct);
        return t is null ? null : ToTemplateDto(t);
    }

    public async Task<Guid> CreateTemplate(Guid tenantId, CreateContractTemplateRequest request, CancellationToken ct)
    {
        var template = new ContractTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description,
            ContractType = request.ContractType,
            DefaultNotes = request.DefaultNotes,
            RenewalAlertDays = request.RenewalAlertDays,
            DefaultValue = request.DefaultValue,
            CreatedAt = DateTime.UtcNow,
            Lines = request.Lines.Select(l => new ContractTemplateLine
            {
                Id = Guid.NewGuid(), TemplateId = Guid.Empty,
                Description = l.Description, Qty = l.Qty, UnitPrice = l.UnitPrice
            }).ToList()
        };
        _db.ContractTemplates.Add(template);
        await _db.SaveChangesAsync(ct);
        return template.Id;
    }

    public async Task UpdateTemplate(Guid id, CreateContractTemplateRequest request, CancellationToken ct)
    {
        var template = await _db.ContractTemplates.Include(t => t.Lines)
            .SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Template not found.");
        template.Name = request.Name;
        template.Description = request.Description;
        template.ContractType = request.ContractType;
        template.DefaultNotes = request.DefaultNotes;
        template.RenewalAlertDays = request.RenewalAlertDays;
        template.DefaultValue = request.DefaultValue;
        _db.ContractTemplateLines.RemoveRange(template.Lines);
        template.Lines = request.Lines.Select(l => new ContractTemplateLine
        {
            Id = Guid.NewGuid(), TemplateId = id,
            Description = l.Description, Qty = l.Qty, UnitPrice = l.UnitPrice
        }).ToList();
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteTemplate(Guid id, CancellationToken ct)
    {
        var template = await _db.ContractTemplates.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Template not found.");
        _db.ContractTemplates.Remove(template);
        await _db.SaveChangesAsync(ct);
    }

    private static ContractTemplateDto ToTemplateDto(ContractTemplate t) => new(
        t.Id, t.Name, t.Description, t.ContractType, t.DefaultNotes,
        t.RenewalAlertDays, t.DefaultValue, t.CreatedAt,
        t.Lines.Select(l => new ContractTemplateLineDto(l.Id, l.Description, l.Qty, l.UnitPrice)).ToList());

    // ── Approval workflow ──────────────────────────────────────────────────────

    public async Task<ApprovalPolicyDto> GetApprovalPolicy(CancellationToken ct)
    {
        var policy = await _db.ContractApprovalPolicies.AsNoTracking()
            .Include(p => p.Steps)
            .FirstOrDefaultAsync(ct);
        if (policy is null)
            return new ApprovalPolicyDto(null, false, null, []);
        return new ApprovalPolicyDto(
            policy.Id, policy.IsEnabled, policy.RequireAboveValue,
            policy.Steps.OrderBy(s => s.Order)
                .Select(s => new ApprovalStepDto(s.Id, s.Order, s.ApproverName, s.ApproverEmail))
                .ToList());
    }

    public async Task SaveApprovalPolicy(Guid tenantId, SaveApprovalPolicyRequest request, CancellationToken ct)
    {
        // Load without Include — steps are managed separately to avoid change-tracker conflicts
        var policy = await _db.ContractApprovalPolicies.FirstOrDefaultAsync(ct);
        if (policy is null)
        {
            policy = new ContractApprovalPolicy { Id = Guid.NewGuid(), TenantId = tenantId };
            _db.ContractApprovalPolicies.Add(policy);
        }
        policy.IsEnabled = request.IsEnabled;
        policy.RequireAboveValue = request.RequireAboveValue;
        policy.UpdatedAt = DateTime.UtcNow;

        // Delete existing steps via raw SQL to bypass the change tracker, then re-add
        await _db.ContractApprovalSteps.Where(s => s.PolicyId == policy.Id).ExecuteDeleteAsync(ct);
        _db.ContractApprovalSteps.AddRange(request.Steps.Select((s, i) => new ContractApprovalStep
        {
            Id = Guid.NewGuid(), PolicyId = policy.Id,
            Order = s.Order > 0 ? s.Order : i + 1,
            ApproverName = s.ApproverName, ApproverEmail = s.ApproverEmail
        }));
        await _db.SaveChangesAsync(ct);
    }

    public async Task SubmitForApproval(Guid contractId, CancellationToken ct)
    {
        var contract = await _db.Contracts.SingleOrDefaultAsync(c => c.Id == contractId, ct)
            ?? throw new InvalidOperationException("Contract not found.");
        var existing = await _db.ContractApprovals
            .FirstOrDefaultAsync(a => a.ContractId == contractId && a.Status == "Pending", ct);
        if (existing is not null) return;
        _db.ContractApprovals.Add(new ContractApproval
        {
            Id = Guid.NewGuid(), TenantId = contract.TenantId,
            ContractId = contractId, Status = "Pending", RequestedAt = DateTime.UtcNow
        });
        contract.Status = "PendingApproval";
        LogEvent(contract.TenantId, contractId, "SubmittedForApproval", "Submitted for approval.");
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ContractApprovalDto>> GetPendingApprovals(CancellationToken ct)
        => await BuildApprovalQuery("Pending", ct);

    public async Task<IReadOnlyList<ContractApprovalDto>> GetApprovalHistory(CancellationToken ct)
        => await BuildApprovalQuery(null, ct);

    private async Task<IReadOnlyList<ContractApprovalDto>> BuildApprovalQuery(string? statusFilter, CancellationToken ct)
    {
        var query = _db.ContractApprovals.AsNoTracking()
            .Join(_db.Contracts.AsNoTracking().IgnoreQueryFilters(),
                a => a.ContractId, c => c.Id,
                (a, c) => new { a, c })
            .Where(x => x.a.TenantId == x.c.TenantId);
        if (statusFilter is not null)
            query = query.Where(x => x.a.Status == statusFilter);
        var rows = await query.OrderByDescending(x => x.a.RequestedAt).ToListAsync(ct);
        return rows.Select(x => new ContractApprovalDto(
            x.a.Id, x.c.Id, x.c.ContractNumber, x.c.Title,
            x.c.PartyName, x.c.ContractType, x.c.Value,
            x.a.Status, x.a.Notes, x.a.RequestedAt,
            x.a.DecidedAt, x.a.DecidedByName)).ToList();
    }

    public async Task ApproveContract(Guid contractId, DecideApprovalRequest request, CancellationToken ct)
    {
        var approval = await _db.ContractApprovals
            .FirstOrDefaultAsync(a => a.ContractId == contractId && a.Status == "Pending", ct)
            ?? throw new InvalidOperationException("No pending approval found.");
        approval.Status = "Approved";
        approval.Notes = request.Notes;
        approval.DecidedByName = request.DecidedByName;
        approval.SignatureType = request.SignatureType;
        approval.SignatureName = request.SignatureName;
        approval.SignatureData = request.SignatureData;
        approval.DecidedAt = DateTime.UtcNow;
        var contract = await _db.Contracts.SingleOrDefaultAsync(c => c.Id == contractId, ct);
        if (contract is not null)
        {
            // Move to PendingSignature if the party hasn't signed yet; otherwise fully Active.
            contract.Status = contract.PartySignedAt.HasValue ? "Active" : "PendingSignature";
            contract.SignatureType = request.SignatureType;
            contract.SignatureName = request.SignatureName;
            contract.SignatureData = request.SignatureData;
            contract.SignedAt = approval.DecidedAt;
            LogEvent(contract.TenantId, contractId, "Approved",
                $"Approved by {request.DecidedByName}." + (request.Notes is not null ? $" Notes: {request.Notes}" : ""),
                request.DecidedByName);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task RejectContract(Guid contractId, DecideApprovalRequest request, CancellationToken ct)
    {
        var approval = await _db.ContractApprovals
            .FirstOrDefaultAsync(a => a.ContractId == contractId && a.Status == "Pending", ct)
            ?? throw new InvalidOperationException("No pending approval found.");
        approval.Status = "Rejected";
        approval.Notes = request.Notes;
        approval.DecidedByName = request.DecidedByName;
        approval.SignatureType = request.SignatureType;
        approval.SignatureName = request.SignatureName;
        approval.SignatureData = request.SignatureData;
        approval.DecidedAt = DateTime.UtcNow;
        var contract = await _db.Contracts.SingleOrDefaultAsync(c => c.Id == contractId, ct);
        if (contract is not null)
        {
            contract.Status = "Draft";
            LogEvent(contract.TenantId, contractId, "Rejected",
                $"Rejected by {request.DecidedByName}." + (request.Notes is not null ? $" Reason: {request.Notes}" : ""),
                request.DecidedByName);
        }
        await _db.SaveChangesAsync(ct);
    }

    // ── Amendment tracking ─────────────────────────────────────────────────────

    public async Task<Guid> AmendContract(Guid contractId, Guid tenantId, AmendContractRequest request, CancellationToken ct)
    {
        var contract = await _db.Contracts.SingleOrDefaultAsync(c => c.Id == contractId, ct)
            ?? throw new InvalidOperationException("Contract not found.");
        var version = await _db.ContractAmendments.CountAsync(a => a.ContractId == contractId, ct) + 1;

        if (request.Title is not null) contract.Title = request.Title;
        if (request.Notes is not null) contract.Notes = request.Notes;
        if (request.Value.HasValue) contract.Value = request.Value.Value;
        if (request.EndDate.HasValue) contract.EndDate = request.EndDate.Value;

        var amendment = new ContractAmendment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ContractId = contractId,
            VersionNumber = version,
            Description = request.Description,
            ChangeType = request.ChangeType,
            AmendedBy = request.AmendedBy,
            AmendedAt = DateTime.UtcNow,
        };
        _db.ContractAmendments.Add(amendment);
        LogEvent(tenantId, contractId, "Amended",
            $"Amendment v{version} ({request.ChangeType}): {request.Description}", request.AmendedBy);
        await _db.SaveChangesAsync(ct);
        return amendment.Id;
    }

    public async Task<IReadOnlyList<ContractAmendmentDto>> GetAmendments(Guid contractId, CancellationToken ct)
    {
        var rows = await _db.ContractAmendments.AsNoTracking()
            .Where(a => a.ContractId == contractId)
            .OrderBy(a => a.VersionNumber)
            .ToListAsync(ct);
        return rows.Select(a => new ContractAmendmentDto(
            a.Id, a.VersionNumber, a.Description, a.ChangeType, a.AmendedBy, a.AmendedAt)).ToList();
    }

    // ── Clause library ─────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ContractClauseDto>> GetAllClauses(CancellationToken ct)
    {
        var rows = await _db.ContractClauses.AsNoTracking()
            .OrderBy(c => c.Category).ThenBy(c => c.Title).ToListAsync(ct);
        return rows.Select(c => new ContractClauseDto(c.Id, c.Title, c.Content, c.Category, c.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateClause(Guid tenantId, SaveClauseRequest request, CancellationToken ct)
    {
        var clause = new ContractClause
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            Title = request.Title, Content = request.Content,
            Category = request.Category, CreatedAt = DateTime.UtcNow,
        };
        _db.ContractClauses.Add(clause);
        await _db.SaveChangesAsync(ct);
        return clause.Id;
    }

    public async Task UpdateClause(Guid id, SaveClauseRequest request, CancellationToken ct)
    {
        var clause = await _db.ContractClauses.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Clause not found.");
        clause.Title = request.Title;
        clause.Content = request.Content;
        clause.Category = request.Category;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteClause(Guid id, CancellationToken ct)
    {
        var clause = await _db.ContractClauses.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Clause not found.");
        _db.ContractClauses.Remove(clause);
        await _db.SaveChangesAsync(ct);
    }

    // ── Bulk generation ────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<Guid>> BulkCreate(Guid tenantId, BulkCreateContractsRequest request, CancellationToken ct)
    {
        var ids = new List<Guid>();
        ContractTemplate? template = null;
        if (request.TemplateId.HasValue)
            template = await _db.ContractTemplates.AsNoTracking()
                .Include(t => t.Lines).SingleOrDefaultAsync(t => t.Id == request.TemplateId.Value, ct);

        var year = DateTime.UtcNow.Year;
        var seq = await _db.Contracts.CountAsync(x => x.CreatedAt.Year == year, ct);

        foreach (var party in request.Parties)
        {
            seq++;
            var lines = (request.Lines.Count > 0 ? request.Lines
                : template?.Lines.Select(l => new ContractLineRequest(l.Description, l.Qty, l.UnitPrice)).ToList()
                ?? []);
            var contract = new Contract
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ContractNumber = $"CON-{year}-{seq:D4}",
                Title = template?.Name ?? $"{request.ContractType} Agreement",
                PartyType = request.PartyType,
                PartyId = party.PartyId,
                PartyName = party.PartyName,
                ContractType = request.ContractType,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                Value = request.Value > 0 ? request.Value : (template?.DefaultValue ?? 0),
                Status = "Draft",
                RenewalAlertDays = request.RenewalAlertDays > 0 ? request.RenewalAlertDays : (template?.RenewalAlertDays ?? 30),
                Notes = request.Notes ?? template?.DefaultNotes,
                CreatedAt = DateTime.UtcNow,
                Lines = lines.Select(l => new ContractLine
                {
                    Id = Guid.NewGuid(), TenantId = tenantId,
                    Description = l.Description, Qty = l.Qty, UnitPrice = l.UnitPrice,
                }).ToList(),
            };
            _db.Contracts.Add(contract);
            LogEvent(tenantId, contract.Id, "Created", $"Contract {contract.ContractNumber} created as Draft (bulk).");
            ids.Add(contract.Id);
        }
        await _db.SaveChangesAsync(ct);
        return ids;
    }
}
