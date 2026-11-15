using MediatR;

namespace ERP.Modules.Crm.Application.Leads.ImportLeads;

public record ImportLeadsCommand(byte[] CsvBytes) : IRequest<ImportLeadsResult>;

public record ImportLeadsResult(int Imported, int Skipped, int Total, IReadOnlyList<string> Errors);
