using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates.UpdateCandidate;

// Email is deliberately excluded — see Candidate.UpdateProfile: it's the
// candidate's login identity for the careers-portal magic-link flow, not just a
// contact field, so it isn't editable here.
public record UpdateCandidateCommand(Guid CandidateId, string FirstName, string LastName, string? Phone) : IRequest;
