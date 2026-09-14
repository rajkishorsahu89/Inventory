using ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;
using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.GetAllEsiProfiles;

public record GetAllEsiProfilesQuery : IRequest<IReadOnlyList<EsiProfileDto>>;
