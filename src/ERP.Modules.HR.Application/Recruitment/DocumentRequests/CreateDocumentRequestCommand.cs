using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public record CreateDocumentRequestCommand(Guid CandidateId, string Title, string? Description) : IRequest<Guid>;
