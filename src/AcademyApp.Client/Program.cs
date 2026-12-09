using System.Globalization;
using AcademyApp.Client;
using AcademyApp.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Indirizzo dell'API da wwwroot/appsettings.json.
var apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("Manca ApiBaseUrl in wwwroot/appsettings.json.");
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

builder.Services.AddMudServices();

// Autenticazione lato client: chi è collegato e con che ruolo.
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<SessioneAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<SessioneAuthStateProvider>());
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UtentiService>();
builder.Services.AddScoped<CorsiService>();
builder.Services.AddScoped<AssegnazioniService>();
builder.Services.AddScoped<StatisticheService>();

// Date e numeri in italiano (calendario, "novembre 2026", "66,67").
// Le date verso l'API si scrivono sempre in formato AAAA-MM-GG (vedi AssegnazioniService).
var italiano = new CultureInfo("it-IT");
CultureInfo.DefaultThreadCurrentCulture = italiano;
CultureInfo.DefaultThreadCurrentUICulture = italiano;

await builder.Build().RunAsync();
