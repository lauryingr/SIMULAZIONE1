using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AcademyApp.Shared.Dtos;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace AcademyApp.Client.Services;

// Dice a Blazor chi è l'utente collegato. La sessione (risposta della login) sta nel
// localStorage del browser, così sopravvive al ricaricamento della pagina.
// Su questo si basano [Authorize], <AuthorizeView> e, più avanti, i menu per ruolo.
public class SessioneAuthStateProvider(IJSRuntime js, HttpClient http) : AuthenticationStateProvider
{
    private const string ChiaveStorage = "academy.sessione";
    private static readonly AuthenticationState Anonimo = new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", ChiaveStorage);
        if (string.IsNullOrEmpty(json))
        {
            return Anonimo;
        }

        var sessione = JsonSerializer.Deserialize<LoginResponse>(json);
        if (sessione == null || TokenScaduto(sessione.Token))
        {
            await CancellaSessioneAsync();
            return Anonimo;
        }

        // Da qui in poi ogni chiamata all'API manda il token.
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessione.Token);

        var identita = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, sessione.UtenteId.ToString()),
            new Claim(ClaimTypes.Name, $"{sessione.Nome} {sessione.Cognome}"),
            new Claim(ClaimTypes.Role, sessione.Ruolo)
        ], authenticationType: "jwt");

        return new AuthenticationState(new ClaimsPrincipal(identita));
    }

    public async Task SalvaSessioneAsync(LoginResponse sessione)
    {
        await js.InvokeVoidAsync("localStorage.setItem", ChiaveStorage, JsonSerializer.Serialize(sessione));
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task CancellaSessioneAsync()
    {
        await js.InvokeVoidAsync("localStorage.removeItem", ChiaveStorage);
        http.DefaultRequestHeaders.Authorization = null;
        NotifyAuthenticationStateChanged(Task.FromResult(Anonimo));
    }

    // Legge "exp" (secondi dal 1970) dalla parte centrale del token.
    // Il client non verifica la firma: quello lo fa l'API. Serve solo a non mostrare
    // l'utente come collegato quando il token è già scaduto.
    private static bool TokenScaduto(string token)
    {
        var parti = token.Split('.');
        if (parti.Length != 3)
        {
            return true;
        }

        var payload = parti[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

        using var documento = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
        if (!documento.RootElement.TryGetProperty("exp", out var exp))
        {
            return true;
        }

        return DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64()) <= DateTimeOffset.UtcNow;
    }
}
