using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.EnrolInPf;

public record EnrolInPfCommand(
    Guid EmployeeId,
    string Uan,
    bool PensionApplicable,
    decimal VoluntaryPfPercentage,
    DateOnly EffectiveFrom) : IRequest<Guid>;
