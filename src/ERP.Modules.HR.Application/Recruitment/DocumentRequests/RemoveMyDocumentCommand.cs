using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public record RemoveMyDocumentCommand(Guid RequestId, Guid CandidateId) : IRequest;
