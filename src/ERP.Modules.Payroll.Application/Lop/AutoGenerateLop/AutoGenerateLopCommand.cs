using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.AutoGenerateLop;

public record AutoGenerateLopCommand(int Month, int Year) : IRequest<IReadOnlyList<LopGenerationResultDto>>;

public record LopGenerationResultDto(
    Guid EmployeeId,
    string EmployeeName,
    decimal AbsentDays,
    bool LopCreated);
