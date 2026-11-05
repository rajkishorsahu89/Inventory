using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public record GetDocumentRequestsQuery(Guid CandidateId) : IRequest<IReadOnlyList<CandidateDocumentRequestDto>>;
