namespace ERP.Modules.HR.Domain.JobHistory;

public interface IEmployeeJobHistoryRepository
{
    Task Add(EmployeeJobHistory entry, CancellationToken cancellationToken);
}
