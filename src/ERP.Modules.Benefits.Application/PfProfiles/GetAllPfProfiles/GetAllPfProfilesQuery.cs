using ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;
using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.GetAllPfProfiles;

public record GetAllPfProfilesQuery : IRequest<IReadOnlyList<PfProfileDto>>;
