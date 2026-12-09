using System.Net;
using System.Net.Http.Json;
using AcademyApp.Shared.Dtos;

namespace AcademyApp.Client.Services;

// Chiamate all'API sugli utenti. Il token lo aggiunge già SessioneAuthStateProvider.
public class UtentiService(HttpClient http)
{
    // Restituisce null se il dipendente è stato creato, altrimenti il messaggio da mostrare.
    public async Task<string?> RegistraDipendenteAsync(RegisterRequest richiesta)
    {
        HttpResponseMessage risposta;
        try
        {
            risposta = await http.PostAsJsonAsync("api/utenti/register", richiesta);
        }
        catch (HttpRequestException)
        {
            return "Impossibile contattare il server. Controlla che l'API sia avviata.";
        }

        if (risposta.IsSuccessStatusCode)
        {
            return null;
        }

        if (risposta.StatusCode == HttpStatusCode.Unauthorized)
        {
            return "Sessione scaduta: esci e accedi di nuovo.";
        }

        var errore = await risposta.Content.ReadFromJsonAsync<ErroreResponse>();
        return errore?.Errore ?? "Operazione non riuscita.";
    }

    // Restituisce l'elenco (Errore null) oppure il messaggio da mostrare (Dipendenti null).
    public async Task<(List<UtenteResponse>? Dipendenti, string? Errore)> GetDipendentiAsync()
    {
        HttpResponseMessage risposta;
        try
        {
            risposta = await http.GetAsync("api/utenti/dipendenti");
        }
        catch (HttpRequestException)
        {
            return (null, "Impossibile contattare il server. Controlla che l'API sia avviata.");
        }

        if (risposta.IsSuccessStatusCode)
        {
            return (await risposta.Content.ReadFromJsonAsync<List<UtenteResponse>>(), null);
        }

        if (risposta.StatusCode == HttpStatusCode.Unauthorized)
        {
            return (null, "Sessione scaduta: esci e accedi di nuovo.");
        }

        var errore = await risposta.Content.ReadFromJsonAsync<ErroreResponse>();
        return (null, errore?.Errore ?? "Impossibile caricare i dipendenti.");
    }
}
