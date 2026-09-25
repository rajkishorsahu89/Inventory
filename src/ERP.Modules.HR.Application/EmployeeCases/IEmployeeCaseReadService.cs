namespace ERP.Modules.HR.Application.EmployeeCases;

public interface IEmployeeCaseReadService
{
    Task<EmployeeCaseDto?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeCaseDto>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeCaseDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    // ESS-only: the self-service "what you've raised" view. Deliberately narrower
    // than GetForEmployee (which EmployeeCasesController's admin view also uses
    // and must keep seeing every case type) — restricted to Grievance-type cases
    // this exact user raised, so a disciplinary case HR filed against this
    // employee (VerbalWarning, PerformanceImprovementPlan, Suspension, ...),
    // including its confidential ResolutionNotes, never reaches their own ESS page.
    Task<IReadOnlyList<EmployeeCaseDto>> GetGrievancesRaisedBy(Guid employeeId, Guid raisedByUserId, CancellationToken cancellationToken);
}
