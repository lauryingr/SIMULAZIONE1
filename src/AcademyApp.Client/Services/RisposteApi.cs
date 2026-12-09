using System.Net;
using System.Net.Http.Json;
using AcademyApp.Shared.Dtos;

namespace AcademyApp.Client.Services;

// Messaggi d'errore comuni a tutte le chiamate all'API.
public static class RisposteApi
{
    public const string ServerNonRaggiungibile = "Impossibile contattare il server. Controlla che l'API sia avviata.";

    // Il messaggio da mostrare per una risposta non riuscita: quello dell'API ({ errore }) se c'è.
    public static async Task<string> MessaggioErroreAsync(HttpResponseMessage risposta)
    {
        if (risposta.StatusCode == HttpStatusCode.Unauthorized)
        {
            return "Sessione scaduta: esci e accedi di nuovo.";
        }

        try
        {
            var errore = await risposta.Content.ReadFromJsonAsync<ErroreResponse>();
            if (!string.IsNullOrWhiteSpace(errore?.Errore))
            {
                return errore.Errore;
            }
        }
        catch (Exception)
        {
            // Corpo vuoto o non JSON (es. 404 di una rotta inesistente): messaggio generico sotto.
        }

        return risposta.StatusCode == HttpStatusCode.NotFound
            ? "Elemento non trovato."
            : "Operazione non riuscita.";
    }

    // Esegue la chiamata e restituisce i dati letti dalla risposta (Errore null)
    // oppure il messaggio da mostrare (Dati null).
    public static async Task<(T? Dati, string? Errore)> InviaAsync<T>(Func<Task<HttpResponseMessage>> chiamata)
    {
        try
        {
            var risposta = await chiamata();
            if (risposta.IsSuccessStatusCode)
            {
                return (await risposta.Content.ReadFromJsonAsync<T>(), null);
            }
            return (default, await MessaggioErroreAsync(risposta));
        }
        catch (HttpRequestException)
        {
            return (default, ServerNonRaggiungibile);
        }
    }

    // Come InviaAsync, per le chiamate senza dati in risposta (es. DELETE):
    // null se è andata bene, altrimenti il messaggio da mostrare.
    public static async Task<string?> InviaSenzaDatiAsync(Func<Task<HttpResponseMessage>> chiamata)
    {
        try
        {
            var risposta = await chiamata();
            return risposta.IsSuccessStatusCode ? null : await MessaggioErroreAsync(risposta);
        }
        catch (HttpRequestException)
        {
            return ServerNonRaggiungibile;
        }
    }
}
