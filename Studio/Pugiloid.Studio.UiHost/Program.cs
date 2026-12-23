#nullable enable
using MindAttic.Components.Electron.Host;
using Pugiloid.Studio.Contract;
using Pugiloid.Studio.UiHost;

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host =>
{
    host.SingleInstance = true;
    host.AppName = "Pugiloid.Studio";
    host.IdleExitAfter = TimeSpan.FromMinutes(2); // a window that crashed leaves nothing running
});
builder.Services.AddSingleton(StudioOptions.Parse(args));
builder.Services.AddSingleton<StudioHost>();
builder.AddContract<IPugiloidStudioMethods, AppMethods>();

var app = builder.Build();
app.MapElectronHost();
app.Services.GetRequiredService<StudioHost>().Start();
app.Run();
