using System.Globalization;
using System.Net.Http.Json;
using AcademyApp.Shared.Dtos;

namespace AcademyApp.Client.Services;

// Filtri dell'elenco assegnazioni: null = filtro non usato.
public class FiltriAssegnazioni
{
    public string? Stato { get; set; }
    public int? CategoriaId { get; set; }
    public int? CorsoId { get; set; }
    public int? DipendenteId { get; set; }
    public DateOnly? ScadenzaDa { get; set; }
    public DateOnly? ScadenzaA { get; set; }
    public int? InScadenzaEntroGiorni { get; set; }
}

// Chiamate all'API sulle assegnazioni.
// Ogni metodo restituisce i dati (Errore null) oppure il messaggio da mostrare.
public class AssegnazioniService(HttpClient http)
{
    public Task<(List<AssegnazioneResponse>? Dati, string? Errore)> GetAssegnazioniAsync(FiltriAssegnazioni filtri)
    {
        var parametri = new List<string>();
        if (filtri.Stato != null) parametri.Add($"stato={filtri.Stato}");
        if (filtri.CategoriaId != null) parametri.Add($"categoriaId={filtri.CategoriaId}");
        if (filtri.CorsoId != null) parametri.Add($"corsoId={filtri.CorsoId}");
        if (filtri.DipendenteId != null) parametri.Add($"dipendenteId={filtri.DipendenteId}");
        // Le date vanno sempre in formato AAAA-MM-GG, qualunque sia la lingua del browser.
        if (filtri.ScadenzaDa != null) parametri.Add($"scadenzaDa={filtri.ScadenzaDa.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        if (filtri.ScadenzaA != null) parametri.Add($"scadenzaA={filtri.ScadenzaA.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        if (filtri.InScadenzaEntroGiorni != null) parametri.Add($"inScadenzaEntroGiorni={filtri.InScadenzaEntroGiorni}");
        var url = parametri.Count == 0 ? "api/assegnazioni-corsi" : "api/assegnazioni-corsi?" + string.Join("&", parametri);

        return RisposteApi.InviaAsync<List<AssegnazioneResponse>>(() => http.GetAsync(url));
    }

    public Task<(AssegnazioneResponse? Dati, string? Errore)> GetAssegnazioneAsync(int id) =>
        RisposteApi.InviaAsync<AssegnazioneResponse>(() => http.GetAsync($"api/assegnazioni-corsi/{id}"));

    public Task<(AssegnazioneResponse? Dati, string? Errore)> CreaAsync(AssegnazioneRequest richiesta) =>
        RisposteApi.InviaAsync<AssegnazioneResponse>(() => http.PostAsJsonAsync("api/assegnazioni-corsi", richiesta));

    public Task<(List<AssegnazioneResponse>? Dati, string? Errore)> CreaMassivaAsync(AssegnazioneMassivaRequest richiesta) =>
        RisposteApi.InviaAsync<List<AssegnazioneResponse>>(() => http.PostAsJsonAsync("api/assegnazioni-corsi/massiva", richiesta));

    public Task<(AssegnazioneResponse? Dati, string? Errore)> ModificaAsync(int id, AssegnazioneRequest richiesta) =>
        RisposteApi.InviaAsync<AssegnazioneResponse>(() => http.PutAsJsonAsync($"api/assegnazioni-corsi/{id}", richiesta));

    public Task<(AssegnazioneResponse? Dati, string? Errore)> CompletaAsync(int id) =>
        RisposteApi.InviaAsync<AssegnazioneResponse>(() => http.PutAsync($"api/assegnazioni-corsi/{id}/completa", null));

    public Task<(AssegnazioneResponse? Dati, string? Errore)> AnnullaAsync(int id, string? motivo) =>
        RisposteApi.InviaAsync<AssegnazioneResponse>(() =>
            http.PutAsJsonAsync($"api/assegnazioni-corsi/{id}/annulla", new AnnullaAssegnazioneRequest { MotivoAnnullamento = motivo }));

    public Task<string?> EliminaAsync(int id) =>
        RisposteApi.InviaSenzaDatiAsync(() => http.DeleteAsync($"api/assegnazioni-corsi/{id}"));
}
