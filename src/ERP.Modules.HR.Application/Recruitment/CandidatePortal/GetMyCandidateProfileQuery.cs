using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public record GetMyCandidateProfileQuery : IRequest<CandidateProfileDto?>;
