using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public record GetMyDocumentRequestsQuery(Guid CandidateId) : IRequest<IReadOnlyList<CandidateDocumentRequestDto>>;
