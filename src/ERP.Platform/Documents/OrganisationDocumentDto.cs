namespace ERP.Platform.Documents;

public record OrganisationDocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Category,
    Guid UploadedByUserId,
    DateTimeOffset UploadedAt,
    Guid RootDocumentId,
    int VersionNumber);

public record OrganisationDocumentDownload(Stream Content, string FileName, string ContentType);
