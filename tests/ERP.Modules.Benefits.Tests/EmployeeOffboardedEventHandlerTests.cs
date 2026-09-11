using ERP.Modules.Benefits.Application;
using ERP.Modules.Benefits.Application.Events;
using ERP.Modules.Benefits.Domain.PfProfiles;
using ERP.Modules.HR.Domain.Employees;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class EmployeeOffboardedEventHandlerTests
{
    private class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => Task.FromResult(0);
    }

    [Fact]
    public async Task Handle_WithApplicableProfile_OptsOutPf()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        var profile = EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", true, 0m, new DateOnly(2026, 1, 1));
        repository.Seed(employeeId, profile);
        var handler = new EmployeeOffboardedEventHandler(repository, new FakeUnitOfWork());

        await handler.Handle(new EmployeeOffboardedEvent(Guid.NewGuid(), employeeId, null), CancellationToken.None);

        Assert.False(profile.PfApplicable);
    }

    [Fact]
    public async Task Handle_WithNoProfile_DoesNotThrow()
    {
        var handler = new EmployeeOffboardedEventHandler(new FakePfProfileRepository(), new FakeUnitOfWork());

        await handler.Handle(new EmployeeOffboardedEvent(Guid.NewGuid(), Guid.NewGuid(), null), CancellationToken.None);
    }

    [Fact]
    public async Task Handle_WithAlreadyOptedOutProfile_DoesNotThrow()
    {
        var employeeId = Guid.NewGuid();
        var repository = new FakePfProfileRepository();
        var profile = EmployeePfProfile.Enrol(Guid.NewGuid(), employeeId, "123456789012", true, 0m, new DateOnly(2026, 1, 1));
        profile.OptOut(new DateOnly(2026, 6, 30));
        repository.Seed(employeeId, profile);
        var handler = new EmployeeOffboardedEventHandler(repository, new FakeUnitOfWork());

        await handler.Handle(new EmployeeOffboardedEvent(Guid.NewGuid(), employeeId, null), CancellationToken.None);
    }
}
