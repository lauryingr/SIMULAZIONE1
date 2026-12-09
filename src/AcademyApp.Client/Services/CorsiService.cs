using System.Net.Http.Json;
using AcademyApp.Shared.Dtos;

namespace AcademyApp.Client.Services;

// Chiamate all'API su categorie e catalogo corsi.
// Ogni metodo restituisce i dati (Errore null) oppure il messaggio da mostrare.
public class CorsiService(HttpClient http)
{
    public Task<(List<CategoriaResponse>? Dati, string? Errore)> GetCategorieAsync() =>
        RisposteApi.InviaAsync<List<CategoriaResponse>>(() => http.GetAsync("api/categorie"));

    public Task<(List<CorsoResponse>? Dati, string? Errore)> GetCorsiAsync(int? categoriaId, bool? attivo)
    {
        var filtri = new List<string>();
        if (categoriaId != null) filtri.Add($"categoriaId={categoriaId}");
        if (attivo != null) filtri.Add($"attivo={attivo.Value.ToString().ToLowerInvariant()}");
        var url = filtri.Count == 0 ? "api/corsi" : "api/corsi?" + string.Join("&", filtri);

        return RisposteApi.InviaAsync<List<CorsoResponse>>(() => http.GetAsync(url));
    }

    public Task<(CorsoResponse? Dati, string? Errore)> GetCorsoAsync(int id) =>
        RisposteApi.InviaAsync<CorsoResponse>(() => http.GetAsync($"api/corsi/{id}"));

    public Task<(CorsoResponse? Dati, string? Errore)> CreaCorsoAsync(CorsoRequest corso) =>
        RisposteApi.InviaAsync<CorsoResponse>(() => http.PostAsJsonAsync("api/corsi", corso));

    public Task<(CorsoResponse? Dati, string? Errore)> ModificaCorsoAsync(int id, CorsoRequest corso) =>
        RisposteApi.InviaAsync<CorsoResponse>(() => http.PutAsJsonAsync($"api/corsi/{id}", corso));

    public Task<(CorsoResponse? Dati, string? Errore)> CambiaStatoAsync(int id, bool attivo) =>
        RisposteApi.InviaAsync<CorsoResponse>(() => http.PutAsync($"api/corsi/{id}/{(attivo ? "riattiva" : "disattiva")}", null));

    // Restituisce null se eliminato, altrimenti il messaggio (es. 409 corso con assegnazioni).
    public Task<string?> EliminaCorsoAsync(int id) =>
        RisposteApi.InviaSenzaDatiAsync(() => http.DeleteAsync($"api/corsi/{id}"));
}
