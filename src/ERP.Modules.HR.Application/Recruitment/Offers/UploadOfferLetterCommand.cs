using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record UploadOfferLetterCommand(Guid TenantId, Guid OfferId, string FileExtension, Stream Content, string OriginalFileName) : IRequest;
