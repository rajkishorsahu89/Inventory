using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ERP.Modules.HR.Application.Employees;

namespace ERP.Api.IntegrationTests.Hr;

// First real slice of controller/handler integration coverage (see ErpApiFixture
// for why this hits a real hosted app + real SQL Server rather than mocking
// anything): Employees is a simple, well-understood CRUD flow, so it's the
// flagship example the pattern gets proven against before extending to other
// controllers — the same "build one flagship, then roll the pattern out" approach
// used for the frontend's table/toolbar redesign this same session.
[Collection("ErpApi")]
public class EmployeesControllerTests
{
    // The API's MVC output formatter camelCases response JSON (ASP.NET Core's
    // default) but request-body binding is already case-insensitive server-side —
    // so only reads (not the PostAsJsonAsync writes below) need this.
    private static readonly JsonSerializerOptions CaseInsensitive = new() { PropertyNameCaseInsensitive = true };

    private readonly ErpApiFixture _fixture;

    public EmployeesControllerTests(ErpApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Create_then_GetAll_returns_the_new_employee()
    {
        var (client, _) = await _fixture.CreateAuthenticatedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/hr/employees", new
        {
            FirstName = "Test",
            LastName = "Employee",
            Email = "test.employee@example.com",
            DateOfJoining = "2024-01-15",
            DepartmentId = (Guid?)null,
            DesignationId = (Guid?)null,
            BranchId = (Guid?)null,
            ManagerId = (Guid?)null,
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var employeeId = await createResponse.Content.ReadFromJsonAsync<Guid>();
        Assert.NotEqual(Guid.Empty, employeeId);

        var listResponse = await client.GetAsync("/api/hr/employees");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var employees = await listResponse.Content.ReadFromJsonAsync<List<EmployeeDto>>(CaseInsensitive);
        Assert.Contains(employees!, e => e.Id == employeeId && e.Email == "test.employee@example.com");
    }

    [Fact]
    public async Task Create_with_no_first_name_returns_400_with_the_validation_message()
    {
        var (client, _) = await _fixture.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/hr/employees", new
        {
            FirstName = "",
            LastName = "Employee",
            Email = "missing.firstname@example.com",
            DateOfJoining = "2024-01-15",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorBody>(CaseInsensitive);
        Assert.Contains("First Name", body!.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAll_without_a_bearer_token_returns_401()
    {
        var client = _fixture.Factory.CreateClient();

        var response = await client.GetAsync("/api/hr/employees");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_employee_created_under_one_tenant_is_invisible_to_another_tenant()
    {
        var (tenantAClient, _) = await _fixture.CreateAuthenticatedClientAsync();
        var (tenantBClient, _) = await _fixture.CreateAuthenticatedClientAsync();

        var createResponse = await tenantAClient.PostAsJsonAsync("/api/hr/employees", new
        {
            FirstName = "Tenant-A-Only",
            LastName = "Employee",
            Email = "tenant-a-only@example.com",
            DateOfJoining = "2024-01-15",
        });
        createResponse.EnsureSuccessStatusCode();
        var employeeId = await createResponse.Content.ReadFromJsonAsync<Guid>();

        var tenantBList = await tenantBClient.GetAsync("/api/hr/employees");
        var tenantBEmployees = await tenantBList.Content.ReadFromJsonAsync<List<EmployeeDto>>(CaseInsensitive);

        Assert.DoesNotContain(tenantBEmployees!, e => e.Id == employeeId);
    }
}

file record ErrorBody(string Error);
