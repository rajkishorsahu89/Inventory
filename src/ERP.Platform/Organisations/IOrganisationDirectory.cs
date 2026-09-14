namespace ERP.Platform.Organisations;

// Deliberately minimal — just the one field (org name) that generated documents
// like payslip PDFs need for a letterhead, not a general Organisation read model.
public interface IOrganisationDirectory
{
    Task<string?> GetName(Guid organisationId, CancellationToken cancellationToken);
}
