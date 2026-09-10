namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;

public interface ISalaryStructureReadService
{
    Task<SalaryStructureDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SalaryStructureDto>> GetAll(CancellationToken cancellationToken);
}
