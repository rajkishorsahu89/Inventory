using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public record AcceptInterviewCommand(Guid InterviewId, Guid CandidateId) : IRequest;
public record DeclineInterviewCommand(Guid InterviewId, Guid CandidateId) : IRequest;
