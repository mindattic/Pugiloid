#nullable enable
using MindAttic.Components.Electron.Host;
using ScrapFighter.Studio.Contract;
using ScrapFighter.Studio.UiHost;

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host =>
{
    host.SingleInstance = true;
    host.AppName = "ScrapFighter.Studio";
    host.IdleExitAfter = TimeSpan.FromMinutes(2); // a window that crashed leaves nothing running
});
builder.Services.AddSingleton(StudioOptions.Parse(args));
builder.Services.AddSingleton<StudioHost>();
builder.AddContract<IScrapFighterStudioMethods, AppMethods>();

var app = builder.Build();
app.MapElectronHost();
app.Services.GetRequiredService<StudioHost>().Start();
app.Run();
