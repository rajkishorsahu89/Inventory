using MediatR;

namespace ERP.Modules.Benefits.Application.EsiProfiles.EnrolInEsi;

public record EnrolInEsiCommand(Guid EmployeeId, string EsiNumber, DateOnly EffectiveFrom) : IRequest<Guid>;
