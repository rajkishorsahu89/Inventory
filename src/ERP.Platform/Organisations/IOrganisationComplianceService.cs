namespace ERP.Platform.Organisations;

// Read/write access to an org's own statutory identifiers (PAN, TAN, registered
// address) — needed as the deductor's identity on Form 16/24Q compliance exports.
// Deliberately separate from IOrganisationDirectory (which stays minimal, just
// GetName, for document letterheads) rather than growing that interface — this is
// a genuinely different concern (editable compliance data vs. a read-only name
// lookup) with its own permission gate.
public interface IOrganisationComplianceService
{
    Task<OrganisationComplianceProfileDto?> Get(Guid organisationId, CancellationToken cancellationToken);

    Task Update(Guid organisationId, string? pan, string? tan, string? registeredAddress, decimal? defaultGstPct, CancellationToken cancellationToken);
}
