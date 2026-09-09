using System.Reflection;
using ERP.Modules.HR.Application.Employees.CreateEmployee;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Infrastructure.Persistence;
using Xunit;

namespace ERP.Architecture.Tests;

// Enforces §6.2 of the architecture plan: "Domain and Application never reference
// Microsoft.EntityFrameworkCore" — this is what keeps the Domain layer unit-testable
// without a database. A failing build here means a layering rule was violated, not
// a false alarm to silence.
public class LayeringTests
{
    [Fact]
    public void Domain_DoesNotReferenceEntityFrameworkCore()
        => AssertNoReferenceTo(typeof(Employee).Assembly, "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Application_DoesNotReferenceEntityFrameworkCore()
        => AssertNoReferenceTo(typeof(CreateEmployeeCommand).Assembly, "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Domain_DoesNotReferenceApplication()
        => AssertNoReferenceTo(typeof(Employee).Assembly, typeof(CreateEmployeeCommand).Assembly.GetName().Name!);

    [Fact]
    public void Domain_DoesNotReferenceInfrastructure()
        => AssertNoReferenceTo(typeof(Employee).Assembly, typeof(HrDbContext).Assembly.GetName().Name!);

    [Fact]
    public void Application_DoesNotReferenceInfrastructure()
        => AssertNoReferenceTo(typeof(CreateEmployeeCommand).Assembly, typeof(HrDbContext).Assembly.GetName().Name!);

    private static void AssertNoReferenceTo(Assembly assembly, string forbiddenAssemblyName)
    {
        var referenced = assembly.GetReferencedAssemblies().Select(a => a.Name);
        Assert.DoesNotContain(forbiddenAssemblyName, referenced);
    }
}
