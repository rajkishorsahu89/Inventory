namespace ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;

public record PfProfileDto(
    Guid Id,
    Guid EmployeeId,
    string Uan,
    bool PfApplicable,
    bool PensionApplicable,
    decimal VoluntaryPfPercentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);
