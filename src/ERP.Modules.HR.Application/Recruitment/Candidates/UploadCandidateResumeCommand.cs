using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public record UploadCandidateResumeCommand(Guid CandidateId, string FileName, long SizeBytes, Stream Content) : IRequest;
