using System.Globalization;
using System.Security.Claims;
using AcademyApp.Api.Data;
using AcademyApp.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademyApp.Api.Controllers;

// Statistiche per mese (della data di assegnazione) e categoria. Le annullate sono escluse.
// Nessun dato → 200 con lista vuota.
[ApiController]
[Route("api/statistiche")]
public class StatisticheController(AcademyDbContext db) : ControllerBase
{
    // GET /api/statistiche/academy?da=AAAA-MM&a=AAAA-MM&categoriaId=...&dipendenteId=...
    [HttpGet("academy")]
    [Authorize(Roles = "Referente")]
    public Task<IActionResult> Academy(string? da, string? a, int? categoriaId, int? dipendenteId) =>
        CalcolaAsync(da, a, categoriaId, dipendenteId);

    // GET /api/statistiche/personali: come sopra, sempre sulle assegnazioni di chi è collegato.
    [HttpGet("personali")]
    [Authorize(Roles = "Dipendente")]
    public Task<IActionResult> Personali(string? da, string? a, int? categoriaId) =>
        CalcolaAsync(da, a, categoriaId, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));

    private async Task<IActionResult> CalcolaAsync(string? da, string? a, int? categoriaId, int? dipendenteId)
    {
        DateOnly? inizio = null;
        DateOnly? meseFinale = null;
        if (da != null)
        {
            if (!LeggiMese(da, out var mese))
            {
                return BadRequest(new { errore = "Il mese 'da' deve essere nel formato AAAA-MM." });
            }
            inizio = mese;
        }
        if (a != null)
        {
            if (!LeggiMese(a, out var mese))
            {
                return BadRequest(new { errore = "Il mese 'a' deve essere nel formato AAAA-MM." });
            }
            meseFinale = mese;
        }
        if (inizio > meseFinale)
        {
            return BadRequest(new { errore = "Il mese 'da' non può essere dopo il mese 'a'." });
        }

        await db.AggiornaScaduteAsync();

        var query = db.Assegnazioni.Where(x => x.Stato != "Annullato");
        if (inizio != null)
        {
            query = query.Where(x => x.DataAssegnazione >= inizio);
        }
        if (meseFinale != null)
        {
            // "<= ultimo giorno del mese": include tutto il mese finale. Non si usa
            // "< primo giorno del mese dopo": con a=9999-12 sarebbe nell'anno 10000 (errore 500).
            var mese = meseFinale.Value;
            var ultimoGiorno = new DateOnly(mese.Year, mese.Month, DateTime.DaysInMonth(mese.Year, mese.Month));
            query = query.Where(x => x.DataAssegnazione <= ultimoGiorno);
        }
        if (categoriaId != null)
        {
            query = query.Where(x => x.Corso.CategoriaId == categoriaId);
        }
        if (dipendenteId != null)
        {
            query = query.Where(x => x.DipendenteId == dipendenteId);
        }

        var gruppi = await query
            .GroupBy(x => new { x.DataAssegnazione.Year, x.DataAssegnazione.Month, Categoria = x.Corso.Categoria.Nome })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                g.Key.Categoria,
                Totale = g.Count(),
                Completati = g.Count(x => x.Stato == "Completato"),
                Scaduti = g.Count(x => x.Stato == "Scaduto"),
                InCorso = g.Count(x => x.Stato == "Assegnato")
            })
            .ToListAsync();

        // Totale non è mai 0 dentro un gruppo: la divisione è sicura.
        var statistiche = gruppi
            .Select(g => new StatisticaResponse
            {
                Mese = $"{g.Year:D4}-{g.Month:D2}",
                Categoria = g.Categoria,
                NumeroAssegnazioni = g.Totale,
                NumeroCompletamenti = g.Completati,
                NumeroScaduti = g.Scaduti,
                NumeroInCorso = g.InCorso,
                PercentualeCompletamento = Math.Round(100m * g.Completati / g.Totale, 2)
            })
            .OrderBy(s => s.Mese)
            .ThenBy(s => s.Categoria)
            .ToList();

        return Ok(statistiche);
    }

    // "2026-11" → 1 novembre 2026. Qualunque altro formato → false.
    private static bool LeggiMese(string testo, out DateOnly mese) =>
        DateOnly.TryParseExact(testo, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out mese);
}
