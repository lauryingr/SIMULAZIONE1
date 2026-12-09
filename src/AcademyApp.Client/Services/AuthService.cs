using System.Net.Http.Json;
using AcademyApp.Shared.Dtos;

namespace AcademyApp.Client.Services;

// Chiamate all'API per login e logout.
public class AuthService(HttpClient http, SessioneAuthStateProvider sessione)
{
    // Restituisce null se la login è riuscita, altrimenti il messaggio da mostrare.
    public async Task<string?> LoginAsync(LoginRequest richiesta)
    {
        HttpResponseMessage risposta;
        try
        {
            risposta = await http.PostAsJsonAsync("api/utenti/login", richiesta);
        }
        catch (HttpRequestException)
        {
            return "Impossibile contattare il server. Controlla che l'API sia avviata.";
        }

        if (!risposta.IsSuccessStatusCode)
        {
            var errore = await risposta.Content.ReadFromJsonAsync<ErroreResponse>();
            return errore?.Errore ?? "Accesso non riuscito.";
        }

        var datiLogin = await risposta.Content.ReadFromJsonAsync<LoginResponse>();
        await sessione.SalvaSessioneAsync(datiLogin!);
        return null;
    }

    public Task LogoutAsync() => sessione.CancellaSessioneAsync();
}
