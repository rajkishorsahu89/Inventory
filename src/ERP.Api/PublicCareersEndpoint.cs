using System.Text.RegularExpressions;
using ERP.Modules.HR.Application.Recruitment.Candidates;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Modules.HR.Infrastructure.Persistence;
using ERP.Platform.Entitlement;
using ERP.Platform.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api;

// A public, unauthenticated careers page per organisation — /careers/{organisationId}
// on the frontend. There is no [AllowAnonymous] concept anywhere in this codebase
// (see LoginEndpoint/PasswordResetEndpoint): unauthenticated, tenant-scoped access is
// always a standalone minimal-API endpoint that talks to a DbContext directly,
// because ITenantContext.TenantId reads the "tid" JWT claim and throws when there is
// none — every module DbContext's query filters depend on it. So this endpoint
// never goes through the module's usual repositories/read services (those assume an
// authenticated caller); it queries HrDbContext directly with .IgnoreQueryFilters()
// plus an explicit organisationId predicate on every entity touched — the same
// pattern documented for platform-admin cross-tenant reads. Never reuse
// JobPostingReadService.Project here: its joins have no per-entity tenant guard of
// their own, so an IgnoreQueryFilters() query built on top of it would go
// cross-tenant.
public static class PublicCareersEndpoint
{
    public static void MapPublicCareersEndpoint(this WebApplication app)
    {
        app.MapGet("/api/public/careers/{orgIdOrSlug}", async (
            string orgIdOrSlug,
            PlatformDbContext platformDb,
            HrDbContext hrDb,
            IEntitlementService entitlementService,
            CancellationToken cancellationToken) =>
        {
            var org = await ResolveCareersOrg(orgIdOrSlug, platformDb, entitlementService, cancellationToken);
            if (org is null)
                return Results.NotFound(new { error = "This careers page could not be found." });

            var organisationId = org.Value.Id;
            var postings = await (
                from j in hrDb.JobPostings.IgnoreQueryFilters().AsNoTracking()
                    .Where(j => j.TenantId == organisationId && j.Status == JobPostingStatus.Open)
                join d in hrDb.Departments.IgnoreQueryFilters().AsNoTracking().Where(d => d.TenantId == organisationId)
                    on j.DepartmentId equals d.Id into departments
                from d in departments.DefaultIfEmpty()
                orderby j.OpenedAt descending
                select new PublicJobPostingSummary(j.Id, j.Title, d != null ? d.Name : null, j.EmploymentType.ToString(), j.PositionsCount, j.OpenedAt)
            ).ToListAsync(cancellationToken);

            return Results.Ok(new PublicCareersPageResponse(org.Value.Id, org.Value.Name, org.Value.LogoUrl, postings));
        });

        app.MapGet("/api/public/careers/{orgIdOrSlug}/postings/{jobPostingId:guid}", async (
            string orgIdOrSlug,
            Guid jobPostingId,
            PlatformDbContext platformDb,
            HrDbContext hrDb,
            IEntitlementService entitlementService,
            CancellationToken cancellationToken) =>
        {
            var org = await ResolveCareersOrg(orgIdOrSlug, platformDb, entitlementService, cancellationToken);
            if (org is null)
                return Results.NotFound(new { error = "This careers page could not be found." });

            var organisationId = org.Value.Id;
            var posting = await (
                from j in hrDb.JobPostings.IgnoreQueryFilters().AsNoTracking()
                    .Where(j => j.TenantId == organisationId && j.Id == jobPostingId && j.Status == JobPostingStatus.Open)
                join d in hrDb.Departments.IgnoreQueryFilters().AsNoTracking().Where(d => d.TenantId == organisationId)
                    on j.DepartmentId equals d.Id into departments
                from d in departments.DefaultIfEmpty()
                select new PublicJobPostingDetail(j.Id, j.Title, d != null ? d.Name : null, j.Description, j.EmploymentType.ToString(), j.PositionsCount, j.OpenedAt)
            ).SingleOrDefaultAsync(cancellationToken);

            return posting is null
                ? Results.NotFound(new { error = "This position is no longer open." })
                : Results.Ok(new { organisationId = org.Value.Id, organisationName = org.Value.Name, logoUrl = org.Value.LogoUrl, posting });
        });

        app.MapPost("/api/public/careers/{orgIdOrSlug}/postings/{jobPostingId:guid}/apply", async (
            string orgIdOrSlug,
            Guid jobPostingId,
            [FromForm] string firstName,
            [FromForm] string lastName,
            [FromForm] string email,
            [FromForm] string? phone,
            IFormFile? resume,
            PlatformDbContext platformDb,
            HrDbContext hrDb,
            IResumeStorage resumeStorage,
            IEntitlementService entitlementService,
            CancellationToken cancellationToken) =>
        {
            var org = await ResolveCareersOrg(orgIdOrSlug, platformDb, entitlementService, cancellationToken);
            if (org is null)
                return Results.NotFound(new { error = "This careers page could not be found." });

            var organisationId = org.Value.Id;
            var postingOpen = await hrDb.JobPostings.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(j => j.TenantId == organisationId && j.Id == jobPostingId && j.Status == JobPostingStatus.Open, cancellationToken);
            if (!postingOpen)
                return Results.NotFound(new { error = "This position is no longer open." });

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email))
                return Results.BadRequest(new { error = "First name, last name, and email are required." });

            if (resume is null || resume.Length == 0)
                return Results.BadRequest(new { error = "A resume is required to apply." });

            var extension = Path.GetExtension(resume.FileName);
            if (!UploadCandidateResumeCommandValidator.AllowedExtensions.Contains(extension))
                return Results.BadRequest(new { error = $"Only {string.Join(", ", UploadCandidateResumeCommandValidator.AllowedExtensions)} files are allowed." });
            if (resume.Length > Candidate.MaxResumeSizeBytes)
                return Results.BadRequest(new { error = "Files larger than 10 MB are not allowed." });

            // Candidate.Create normalizes email on write; the lookup here has to match
            // that same normalization, or "Jane@x.com" on a second visit would miss the
            // "jane@x.com" record created on the first and silently create a duplicate.
            var normalizedEmail = email.Trim().ToLowerInvariant();
            var candidate = await hrDb.Candidates.IgnoreQueryFilters()
                .SingleOrDefaultAsync(c => c.TenantId == organisationId && c.Email == normalizedEmail, cancellationToken);
            if (candidate is null)
            {
                candidate = Candidate.Create(organisationId, firstName, lastName, email, phone);
                hrDb.Candidates.Add(candidate);
            }

            var alreadyApplied = await hrDb.JobApplications.IgnoreQueryFilters()
                .AnyAsync(a => a.TenantId == organisationId && a.CandidateId == candidate.Id && a.JobPostingId == jobPostingId, cancellationToken);
            if (alreadyApplied)
                return Results.Conflict(new { error = "You've already applied to this position." });

            await using (var stream = resume.OpenReadStream())
            {
                var storageKey = await resumeStorage.Save(organisationId, candidate.Id, extension, stream, cancellationToken);
                candidate.AttachResume(storageKey, resume.FileName);
            }

            var application = JobApplication.Create(organisationId, jobPostingId, candidate.Id, ApplicationSource.CareerSite);
            hrDb.JobApplications.Add(application);

            await hrDb.SaveChangesAsync(cancellationToken);

            return Results.Ok(new { message = "Application submitted." });
        }).RequireRateLimiting("AuthEndpoints").DisableAntiforgery();
    }

    // A careers page only makes sense for an org that (a) exists and (b) currently
    // has HR entitled — same "no module, no page" reasoning RequireModuleAttribute
    // applies to authenticated HR endpoints, just re-derived here since that
    // attribute itself requires a JWT claim this caller doesn't have.
    // Accepts either a GUID string or a URL slug derived from the org name.
    internal static async Task<(Guid Id, string Name, string? LogoUrl)?> ResolveCareersOrg(
        string orgIdOrSlug, PlatformDbContext platformDb, IEntitlementService entitlementService, CancellationToken cancellationToken)
    {
        Guid organisationId;
        if (!Guid.TryParse(orgIdOrSlug, out organisationId))
        {
            var slug = orgIdOrSlug.Trim().ToLowerInvariant();
            var allOrgs = await platformDb.Organisations
                .Select(o => new { o.Id, o.Name })
                .ToListAsync(cancellationToken);
            var match = allOrgs.FirstOrDefault(o => Slugify(o.Name) == slug);
            if (match is null) return null;
            organisationId = match.Id;
        }

        var org = await platformDb.Organisations
            .Where(o => o.Id == organisationId)
            .Select(o => new { o.Name, o.LogoUrl })
            .SingleOrDefaultAsync(cancellationToken);
        if (org is null)
            return null;

        return await entitlementService.HasModule(organisationId, "HR", cancellationToken)
            ? (organisationId, org.Name, org.LogoUrl)
            : null;
    }

    internal static string Slugify(string name) =>
        Regex.Replace(
            Regex.Replace(name.Trim().ToLowerInvariant(), @"[^a-z0-9\s-]", ""),
            @"[\s-]+", "-")
        .Trim('-');
}

public record PublicJobPostingSummary(Guid Id, string Title, string? DepartmentName, string EmploymentType, int PositionsCount, DateTimeOffset OpenedAt);
public record PublicJobPostingDetail(Guid Id, string Title, string? DepartmentName, string? Description, string EmploymentType, int PositionsCount, DateTimeOffset OpenedAt);
public record PublicCareersPageResponse(Guid OrganisationId, string OrganisationName, string? LogoUrl, IReadOnlyList<PublicJobPostingSummary> Postings);
