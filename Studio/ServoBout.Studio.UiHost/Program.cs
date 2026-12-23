#nullable enable
using MindAttic.Components.Electron.Host;
using ServoBout.Studio.Contract;
using ServoBout.Studio.UiHost;

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host =>
{
    host.SingleInstance = true;
    host.AppName = "ServoBout.Studio";
    host.IdleExitAfter = TimeSpan.FromMinutes(2); // a window that crashed leaves nothing running
});
builder.Services.AddSingleton(StudioOptions.Parse(args));
builder.Services.AddSingleton<StudioHost>();
builder.AddContract<IServoBoutStudioMethods, AppMethods>();

var app = builder.Build();
app.MapElectronHost();
app.Services.GetRequiredService<StudioHost>().Start();
app.Run();
