using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public record DownloadUploadedOfferLetterQuery(Guid OfferId) : IRequest<Stream?>;
