using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class CustomerStatementPdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public CustomerStatementPdfBuilder(ISalesService sales, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _sales = sales;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<(byte[] Pdf, string CustomerName)?> Build(Guid customerId, CancellationToken ct)
    {
        var stmt = await _sales.GetCustomerStatement(customerId, ct);
        if (stmt is null) return null;

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        var lines = stmt.Lines.Select(l => new CustomerStatementLineModel(
            l.InvoiceNumber,
            l.InvoiceDate,
            l.DueDate,
            l.TotalAmount,
            l.AmountPaid,
            l.Balance,
            l.Status)).ToList();

        var model = new CustomerStatementPdfModel(
            orgName,
            stmt.CustomerName,
            DateTime.UtcNow,
            stmt.TotalInvoiced,
            stmt.TotalPaid,
            stmt.TotalOutstanding,
            lines);

        var pdf = new CustomerStatementDocument(model).GeneratePdf();
        return (pdf, stmt.CustomerName);
    }
}
