using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public record UpdateMyCandidateProfileCommand(string FirstName, string LastName, string? Phone) : IRequest;
