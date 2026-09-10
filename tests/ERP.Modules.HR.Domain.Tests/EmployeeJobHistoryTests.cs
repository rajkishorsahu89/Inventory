using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.JobHistory;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class EmployeeJobHistoryTests
{
    [Fact]
    public void Record_WithValidData_SetsFields()
    {
        var employeeId = Guid.NewGuid();
        var departmentId = Guid.NewGuid();

        var entry = EmployeeJobHistory.Record(
            Guid.NewGuid(), employeeId, new DateOnly(2026, 1, 15), departmentId, null, null, null, "Joined");

        Assert.Equal(employeeId, entry.EmployeeId);
        Assert.Equal(departmentId, entry.DepartmentId);
        Assert.Equal("Joined", entry.ChangeReason);
    }

    [Fact]
    public void Record_WithEmptyReason_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            EmployeeJobHistory.Record(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 15), null, null, null, null, ""));
}
