using System.Globalization;
using AcademyApp.Shared.Dtos;

namespace AcademyApp.Client.Services;

// Chiamate all'API sulle statistiche. Il mese si passa come primo giorno del mese.
public class StatisticheService(HttpClient http)
{
    // Referente: tutte le assegnazioni, con filtro facoltativo sul dipendente.
    public Task<(List<StatisticaResponse>? Dati, string? Errore)> GetAcademyAsync(DateOnly? da, DateOnly? a, int? categoriaId, int? dipendenteId) =>
        RisposteApi.InviaAsync<List<StatisticaResponse>>(() => http.GetAsync(CreaUrl("api/statistiche/academy", da, a, categoriaId, dipendenteId)));

    // Dipendente: solo le sue (l'API usa l'id del token).
    public Task<(List<StatisticaResponse>? Dati, string? Errore)> GetPersonaliAsync(DateOnly? da, DateOnly? a, int? categoriaId) =>
        RisposteApi.InviaAsync<List<StatisticaResponse>>(() => http.GetAsync(CreaUrl("api/statistiche/personali", da, a, categoriaId, null)));

    private static string CreaUrl(string percorso, DateOnly? da, DateOnly? a, int? categoriaId, int? dipendenteId)
    {
        var parametri = new List<string>();
        if (da != null) parametri.Add($"da={da.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture)}");
        if (a != null) parametri.Add($"a={a.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture)}");
        if (categoriaId != null) parametri.Add($"categoriaId={categoriaId}");
        if (dipendenteId != null) parametri.Add($"dipendenteId={dipendenteId}");
        return parametri.Count == 0 ? percorso : percorso + "?" + string.Join("&", parametri);
    }
}
