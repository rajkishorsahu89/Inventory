namespace ERP.Modules.Payroll.Domain.SalaryStructures;

public interface ISalaryStructureRepository
{
    Task<SalaryStructure?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken);
    Task Add(SalaryStructure salaryStructure, CancellationToken cancellationToken);
}
