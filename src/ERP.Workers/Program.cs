using ERP.BuildingBlocks.MultiTenancy;
using ERP.Infrastructure;
using ERP.Modules.Assets.Infrastructure;
using ERP.Modules.Finance.Infrastructure;
using ERP.Modules.HR.Infrastructure;
using ERP.Modules.Sales.Infrastructure;
using ERP.Platform;
using ERP.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddPlatform(builder.Configuration);
builder.Services.AddHrModule(builder.Configuration);
builder.Services.AddAssetsModule(builder.Configuration);
builder.Services.AddFinanceModule(builder.Configuration);
builder.Services.AddSalesModule(builder.Configuration);

// AddErpInfrastructure registers ISecretProtector + a matching-named DataProtection
// key ring (needed to decrypt a device's vendor API credential — the same keys
// ERP.Api encrypted it with, since both processes run under the same "AdvancedERP"
// application name) along with the HTTP-request-based TenantContext, which doesn't
// apply here. The two registrations below run after it and take over ITenantContext
// for this process — last registration wins — without needing a second copy of the
// DataProtection setup.
builder.Services.AddErpInfrastructure();
builder.Services.AddScoped<WorkerTenantContext>();
builder.Services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<WorkerTenantContext>());

builder.Services.AddHostedService<TrialExpiryWorker>();
builder.Services.AddHostedService<BiometricPullSyncWorker>();
builder.Services.AddHostedService<DeadDeviceAlertWorker>();
builder.Services.AddHostedService<SurveyAutoCloseWorker>();
builder.Services.AddHostedService<AssetExpiryAlertWorker>();
builder.Services.AddHostedService<RecurringJournalWorker>();
builder.Services.AddHostedService<OverdueInvoiceReminderWorker>();

var host = builder.Build();
host.Run();
