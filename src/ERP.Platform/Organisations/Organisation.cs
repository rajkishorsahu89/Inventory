using ERP.BuildingBlocks.Domain;
using PanValidator = ERP.BuildingBlocks.Compliance.Pan;
using TanValidator = ERP.BuildingBlocks.Compliance.Tan;

namespace ERP.Platform.Organisations;

// The tenant root — Organisation.Id is the TenantId used everywhere else (§4).
public class Organisation
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    // Statutory identifiers needed on Form 16/24Q as the deductor's identity — all
    // optional (an org exists before it ever runs payroll compliance exports), set
    // via UpdateComplianceProfile, never at Create/CreateWithId (those are signup-
    // time concerns, this is a later admin task).
    public string? Pan { get; private set; }
    public string? Tan { get; private set; }
    public string? RegisteredAddress { get; private set; }
    public decimal? DefaultGstPct { get; private set; }

    // Branding/display settings — all optional, set via UpdateProfile, same
    // "not required on day one" treatment as the compliance fields above. Nothing
    // in this codebase currently converts a date using Timezone or formats text
    // using Locale — they're stored and shown back, not yet wired into date
    // rendering elsewhere, which is an honest limit worth knowing about rather
    // than something to silently claim is handled.
    public string? LogoUrl { get; private set; }
    public string? Timezone { get; private set; }
    public string? Locale { get; private set; }
    public string? Currency { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Website { get; private set; }

    // Org-wide security policy, distinct from branding/display above — a tenant
    // admin can require every user in the org to have TOTP MFA enabled (§6.6) on
    // top of the existing per-user self-service opt-in (MeController). Defaults to
    // false so this is opt-in per tenant, never silently locking out an org that
    // never asked for it.
    public bool RequireMfaForAllUsers { get; private set; }

    // Opt-in AI feature flag — enables AI-powered reports and section summaries
    // across all modules. Defaults to false so no org gets AI calls made on its
    // behalf without an explicit choice by an admin.
    public bool AiEnabled { get; private set; }

    // Comma-separated list of module IDs that have AI enabled (e.g. "crm,hr").
    // Null means all modules are enabled (no per-module restriction).
    public string? AiEnabledModules { get; private set; }

    // Employee activity monitoring — tracks browser-based active/idle presence
    // while using the ERP. Off by default; opt-in per tenant.
    public bool ActivityMonitoringEnabled { get; private set; }

    // Whether to accept inbound syncs from the ActivityWatch desktop agent.
    // Only meaningful when ActivityMonitoringEnabled is true.
    public bool ActivityWatchSyncEnabled { get; private set; }

    // Comma-separated DayOfWeek integers that are working days for this org,
    // e.g. "1,2,3,4,5" = Mon–Fri. Null/empty → default Mon–Fri.
    public string? WorkingDays { get; private set; }

    // Comma-separated CIDR ranges (e.g. "203.0.113.0/24,10.0.0.0/8") that are
    // allowed to access the ERP. Null/empty means no IP restriction.
    public string? IpAllowlist { get; private set; }

    private Organisation()
    {
        // EF Core
    }

    public static Organisation Create(string name)
        => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = DateTime.UtcNow
        };

    // For seeding/import scenarios where the id is already known (e.g. a JWT already
    // carries the tenant id it was issued for) rather than a fresh signup.
    public static Organisation CreateWithId(Guid id, string name)
        => new()
        {
            Id = id,
            Name = name,
            CreatedAt = DateTime.UtcNow
        };

    public void UpdateComplianceProfile(string? pan, string? tan, string? registeredAddress, decimal? defaultGstPct = null)
    {
        if (!PanValidator.IsValid(pan))
            throw new DomainException("PAN must be in the format AAAAA9999A.");
        if (!TanValidator.IsValid(tan))
            throw new DomainException("TAN must be in the format AAAA99999A.");
        if (defaultGstPct is < 0 or > 100)
            throw new DomainException("Default GST % must be between 0 and 100.");

        Pan = string.IsNullOrWhiteSpace(pan) ? null : PanValidator.Normalize(pan);
        Tan = string.IsNullOrWhiteSpace(tan) ? null : TanValidator.Normalize(tan);
        RegisteredAddress = registeredAddress;
        DefaultGstPct = defaultGstPct;
    }

    public void UpdateProfile(string name, string? logoUrl, string? timezone, string? locale, string? currency = null,
        string? phone = null, string? email = null, string? website = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Organisation name is required.");
        if (!string.IsNullOrWhiteSpace(logoUrl) && !Uri.TryCreate(logoUrl, UriKind.Absolute, out _))
            throw new DomainException("Logo URL must be a valid absolute URL.");
        if (!string.IsNullOrWhiteSpace(timezone) && !IsKnownTimezone(timezone))
            throw new DomainException($"'{timezone}' is not a recognised timezone.");

        Name = name;
        LogoUrl = string.IsNullOrWhiteSpace(logoUrl) ? null : logoUrl;
        Timezone = string.IsNullOrWhiteSpace(timezone) ? null : timezone;
        Locale = string.IsNullOrWhiteSpace(locale) ? null : locale;
        Currency = string.IsNullOrWhiteSpace(currency) ? null : currency.ToUpperInvariant();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Website = string.IsNullOrWhiteSpace(website) ? null : website.Trim();
    }

    public void SetMfaRequirement(bool required)
    {
        RequireMfaForAllUsers = required;
    }

    public void SetAiEnabled(bool enabled)
    {
        AiEnabled = enabled;
    }

    public void SetActivityMonitoring(bool enabled, bool activityWatchSync)
    {
        ActivityMonitoringEnabled = enabled;
        ActivityWatchSyncEnabled = activityWatchSync;
    }

    public void SetWorkingDays(IReadOnlyList<int> days)
    {
        if (days == null || days.Count == 0)
            throw new DomainException("At least one working day must be selected.");
        if (days.Any(d => d < 0 || d > 6))
            throw new DomainException("Working days must be valid day-of-week values (0=Sun … 6=Sat).");
        WorkingDays = string.Join(',', days.Distinct().OrderBy(d => d));
    }

    public IReadOnlyList<int> GetWorkingDays()
    {
        if (string.IsNullOrWhiteSpace(WorkingDays))
            return [1, 2, 3, 4, 5]; // default Mon–Fri
        return WorkingDays.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(int.Parse).ToList();
    }

    public void SetAiEnabledModules(IReadOnlyList<string>? moduleIds)
    {
        AiEnabledModules = (moduleIds == null || moduleIds.Count == 0)
            ? null
            : string.Join(',', moduleIds.Select(m => m.ToLowerInvariant()));
    }

    public void SetIpAllowlist(string? cidrList)
    {
        IpAllowlist = string.IsNullOrWhiteSpace(cidrList) ? null : cidrList.Trim();
    }

    public IReadOnlyList<string> GetAllowedCidrs()
    {
        if (string.IsNullOrWhiteSpace(IpAllowlist)) return [];
        return IpAllowlist.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public IReadOnlyList<string> GetAiEnabledModuleIds()
    {
        if (string.IsNullOrWhiteSpace(AiEnabledModules)) return [];
        return AiEnabledModules.Split(',', StringSplitOptions.RemoveEmptyEntries);
    }

    private static bool IsKnownTimezone(string timezone)
    {
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(timezone);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}
