using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public record CreateCandidateCommand(string FirstName, string LastName, string Email, string? Phone) : IRequest<Guid>;
