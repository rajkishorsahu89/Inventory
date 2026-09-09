using ERP.Platform;
using ERP.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddPlatform(builder.Configuration);
builder.Services.AddHostedService<TrialExpiryWorker>();

var host = builder.Build();
host.Run();
