using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.GetLopEntries;

public record GetLopEntriesQuery(int? Month, int? Year) : IRequest<IReadOnlyList<LopEntryDto>>;
