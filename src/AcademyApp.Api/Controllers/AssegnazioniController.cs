using System.Linq.Expressions;
using System.Security.Claims;
using AcademyApp.Api.Data;
using AcademyApp.Api.Models;
using AcademyApp.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademyApp.Api.Controllers;

// Assegnazioni dei corsi ai dipendenti.
// Elenco e dettaglio: referente e dipendente (il dipendente vede solo le sue).
// Completa: solo dipendente. Tutto il resto: solo referente.
[ApiController]
[Route("api/assegnazioni-corsi")]
public class AssegnazioniController(AcademyDbContext db) : ControllerBase
{
    private static readonly string[] StatiValidi = ["Assegnato", "Completato", "Scaduto", "Annullato"];

    private static DateOnly Oggi => DateOnly.FromDateTime(DateTime.Today);
    private int UtenteId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool IsDipendente => User.IsInRole("Dipendente");

    // GET /api/assegnazioni-corsi?stato=...&categoriaId=...&corsoId=...&dipendenteId=...
    //     &scadenzaDa=AAAA-MM-GG&scadenzaA=AAAA-MM-GG&inScadenzaEntroGiorni=N
    // Il dipendente vede solo le sue: il suo dipendenteId (se lo passa) viene ignorato.
    [HttpGet]
    public async Task<IActionResult> GetAssegnazioni(string? stato, int? categoriaId, int? corsoId,
        int? dipendenteId, DateOnly? scadenzaDa, DateOnly? scadenzaA, int? inScadenzaEntroGiorni)
    {
        if (stato != null && !StatiValidi.Contains(stato))
        {
            return BadRequest(new { errore = "Lo stato deve essere Assegnato, Completato, Scaduto o Annullato." });
        }
        if (scadenzaDa > scadenzaA)
        {
            return BadRequest(new { errore = "La data 'scadenzaDa' non può essere dopo 'scadenzaA'." });
        }
        if (inScadenzaEntroGiorni <= 0)
        {
            return BadRequest(new { errore = "'inScadenzaEntroGiorni' deve essere un numero maggiore di 0." });
        }

        await db.AggiornaScaduteAsync();

        if (IsDipendente)
        {
            dipendenteId = UtenteId;
        }

        var query = db.Assegnazioni.AsQueryable();
        if (dipendenteId != null)
        {
            query = query.Where(a => a.DipendenteId == dipendenteId);
        }
        if (stato != null)
        {
            query = query.Where(a => a.Stato == stato);
        }
        if (categoriaId != null)
        {
            query = query.Where(a => a.Corso.CategoriaId == categoriaId);
        }
        if (corsoId != null)
        {
            query = query.Where(a => a.CorsoId == corsoId);
        }
        if (scadenzaDa != null)
        {
            query = query.Where(a => a.DataScadenza >= scadenzaDa);
        }
        if (scadenzaA != null)
        {
            query = query.Where(a => a.DataScadenza <= scadenzaA);
        }
        if (inScadenzaEntroGiorni != null)
        {
            var oggi = Oggi;
            // Math.Min: con un numero enorme di giorni AddDays andrebbe oltre l'anno 9999 (errore 500).
            var giorni = Math.Min(inScadenzaEntroGiorni.Value, DateOnly.MaxValue.DayNumber - oggi.DayNumber);
            var limite = oggi.AddDays(giorni);
            query = query.Where(a => a.Stato == "Assegnato" && a.DataScadenza >= oggi && a.DataScadenza <= limite);
        }

        var assegnazioni = await query
            .OrderBy(a => a.DataScadenza)
            .ThenBy(a => a.AssegnazioneId)
            .Select(Proiezione)
            .ToListAsync();

        return Ok(assegnazioni);
    }

    // GET /api/assegnazioni-corsi/{id}: 404 se non esiste o (per il dipendente) se non è sua.
    // Dipendente e assegnazione scaduta → 409: il corso scaduto non è più accessibile.
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAssegnazione(int id)
    {
        await db.AggiornaScaduteAsync();

        var query = db.Assegnazioni.Where(a => a.AssegnazioneId == id);
        if (IsDipendente)
        {
            var utenteId = UtenteId;
            query = query.Where(a => a.DipendenteId == utenteId);
        }

        var assegnazione = await query.Select(Proiezione).FirstOrDefaultAsync();
        if (assegnazione == null)
        {
            return NotFound(new { errore = "Assegnazione non trovata." });
        }
        if (IsDipendente && assegnazione.Stato == "Scaduto")
        {
            return Conflict(new { errore = "Il corso è scaduto e non è più accessibile." });
        }
        return Ok(assegnazione);
    }

    // POST /api/assegnazioni-corsi: stato "Assegnato" e dataAssegnazione = oggi, decisi qui.
    [HttpPost]
    [Authorize(Roles = "Referente")]
    public async Task<IActionResult> CreaAssegnazione(AssegnazioneRequest request)
    {
        // Prima dei controlli: una "Assegnato" già scaduta darebbe un falso 409 di doppione.
        await db.AggiornaScaduteAsync();

        var errore = await ControllaAssegnazioneAsync(request.CorsoId, request.DipendenteId, request.DataScadenza!.Value, null);
        if (errore != null)
        {
            return errore;
        }

        var assegnazione = new AssegnazioneCorso
        {
            CorsoId = request.CorsoId,
            DipendenteId = request.DipendenteId,
            DataAssegnazione = Oggi,
            DataScadenza = request.DataScadenza.Value,
            Stato = "Assegnato"
        };
        db.Assegnazioni.Add(assegnazione);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, await LeggiAsync(assegnazione.AssegnazioneId));
    }

    // POST /api/assegnazioni-corsi/massiva: tutto o niente. Se anche un solo dipendente
    // non va bene non si inserisce nulla, e la risposta dice quali (dipendentiIds).
    [HttpPost("massiva")]
    [Authorize(Roles = "Referente")]
    public async Task<IActionResult> CreaAssegnazioniMassive(AssegnazioneMassivaRequest request)
    {
        await db.AggiornaScaduteAsync();

        var erroreCorso = await ControllaCorsoAsync(request.CorsoId);
        if (erroreCorso != null)
        {
            return erroreCorso;
        }

        // Distinct: lo stesso id ripetuto nella lista non crea due assegnazioni.
        var ids = request.DipendentiIds.Distinct().ToList();

        var dipendentiValidi = await db.Utenti
            .Where(u => ids.Contains(u.UtenteId) && u.Ruolo == "Dipendente")
            .Select(u => u.UtenteId)
            .ToListAsync();
        var nonValidi = ids.Except(dipendentiValidi).ToList();
        if (nonValidi.Count > 0)
        {
            return BadRequest(new
            {
                errore = $"Questi id non corrispondono a dipendenti: {string.Join(", ", nonValidi)}.",
                dipendentiIds = nonValidi
            });
        }

        if (request.DataScadenza!.Value < Oggi)
        {
            return BadRequest(new { errore = "La data di scadenza non può essere precedente a oggi." });
        }

        var giaAssegnati = await db.Assegnazioni
            .Where(a => a.CorsoId == request.CorsoId && a.Stato == "Assegnato" && ids.Contains(a.DipendenteId))
            .Select(a => new { a.DipendenteId, a.Dipendente.Nome, a.Dipendente.Cognome })
            .ToListAsync();
        if (giaAssegnati.Count > 0)
        {
            var nomi = giaAssegnati.Select(d => $"{d.Nome} {d.Cognome}");
            return Conflict(new
            {
                errore = $"Hanno già questo corso assegnato: {string.Join(", ", nomi)}.",
                dipendentiIds = giaAssegnati.Select(d => d.DipendenteId).ToList()
            });
        }

        var nuove = ids.Select(dipendenteId => new AssegnazioneCorso
        {
            CorsoId = request.CorsoId,
            DipendenteId = dipendenteId,
            DataAssegnazione = Oggi,
            DataScadenza = request.DataScadenza.Value,
            Stato = "Assegnato"
        }).ToList();
        db.Assegnazioni.AddRange(nuove);
        // Un solo SaveChanges = una sola transazione: o entrano tutte o nessuna.
        await db.SaveChangesAsync();

        var nuoviIds = nuove.Select(a => a.AssegnazioneId).ToList();
        var create = await db.Assegnazioni
            .Where(a => nuoviIds.Contains(a.AssegnazioneId))
            .OrderBy(a => a.Dipendente.Cognome).ThenBy(a => a.Dipendente.Nome)
            .Select(Proiezione)
            .ToListAsync();
        return StatusCode(StatusCodes.Status201Created, create);
    }

    // PUT /api/assegnazioni-corsi/{id}: cambia corso, dipendente e scadenza e rimette
    // lo stato ad "Assegnato" (anche se era "Scaduto"). La dataAssegnazione non cambia.
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Referente")]
    public async Task<IActionResult> ModificaAssegnazione(int id, AssegnazioneRequest request)
    {
        await db.AggiornaScaduteAsync();

        var assegnazione = await db.Assegnazioni.FindAsync(id);
        if (assegnazione == null)
        {
            return NotFound(new { errore = "Assegnazione non trovata." });
        }
        if (assegnazione.Stato == "Completato" || assegnazione.Stato == "Annullato")
        {
            return Conflict(new { errore = "Un'assegnazione completata o annullata non si può modificare." });
        }

        var errore = await ControllaAssegnazioneAsync(request.CorsoId, request.DipendenteId, request.DataScadenza!.Value, id);
        if (errore != null)
        {
            return errore;
        }

        assegnazione.CorsoId = request.CorsoId;
        assegnazione.DipendenteId = request.DipendenteId;
        assegnazione.DataScadenza = request.DataScadenza.Value;
        assegnazione.Stato = "Assegnato";
        await db.SaveChangesAsync();

        return Ok(await LeggiAsync(id));
    }

    // PUT /api/assegnazioni-corsi/{id}/completa: solo il dipendente, solo sulle sue (404 altrimenti).
    [HttpPut("{id:int}/completa")]
    [Authorize(Roles = "Dipendente")]
    public async Task<IActionResult> Completa(int id)
    {
        await db.AggiornaScaduteAsync();

        var utenteId = UtenteId;
        var assegnazione = await db.Assegnazioni
            .Include(a => a.Corso)
            .FirstOrDefaultAsync(a => a.AssegnazioneId == id && a.DipendenteId == utenteId);
        if (assegnazione == null)
        {
            return NotFound(new { errore = "Assegnazione non trovata." });
        }

        switch (assegnazione.Stato)
        {
            case "Completato":
                return Conflict(new { errore = "Il corso è già stato completato." });
            case "Scaduto":
                return Conflict(new { errore = "Il corso è scaduto e non si può più completare." });
            case "Annullato":
                return Conflict(new { errore = "L'assegnazione è stata annullata." });
        }
        if (!assegnazione.Corso.Attivo)
        {
            return Conflict(new { errore = "Il corso non è più attivo e non si può completare." });
        }

        assegnazione.Stato = "Completato";
        assegnazione.DataCompletamento = Oggi;
        await db.SaveChangesAsync();

        return Ok(await LeggiAsync(id));
    }

    // PUT /api/assegnazioni-corsi/{id}/annulla: body facoltativo con il motivo.
    // La riga resta nel db come storico.
    [HttpPut("{id:int}/annulla")]
    [Authorize(Roles = "Referente")]
    public async Task<IActionResult> Annulla(int id, AnnullaAssegnazioneRequest? request)
    {
        var assegnazione = await db.Assegnazioni.FindAsync(id);
        if (assegnazione == null)
        {
            return NotFound(new { errore = "Assegnazione non trovata." });
        }
        if (assegnazione.Stato == "Annullato")
        {
            return Conflict(new { errore = "L'assegnazione è già annullata." });
        }
        if (assegnazione.Stato == "Completato")
        {
            return Conflict(new { errore = "Un corso completato non si può annullare." });
        }

        var motivo = request?.MotivoAnnullamento?.Trim();
        assegnazione.Stato = "Annullato";
        assegnazione.MotivoAnnullamento = string.IsNullOrEmpty(motivo) ? null : motivo;
        await db.SaveChangesAsync();

        return Ok(await LeggiAsync(id));
    }

    // DELETE /api/assegnazioni-corsi/{id}: solo se già annullata (409 altrimenti).
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Referente")]
    public async Task<IActionResult> EliminaAssegnazione(int id)
    {
        var assegnazione = await db.Assegnazioni.FindAsync(id);
        if (assegnazione == null)
        {
            return NotFound(new { errore = "Assegnazione non trovata." });
        }
        if (assegnazione.Stato != "Annullato")
        {
            return Conflict(new { errore = "Si possono eliminare solo le assegnazioni annullate: prima annullala." });
        }

        db.Assegnazioni.Remove(assegnazione);
        await db.SaveChangesAsync();
        return Ok();
    }

    // Controlli comuni a POST e PUT. escludiId = l'assegnazione che si sta modificando,
    // che non conta come doppione di sé stessa. Restituisce null se è tutto valido.
    private async Task<IActionResult?> ControllaAssegnazioneAsync(int corsoId, int dipendenteId, DateOnly dataScadenza, int? escludiId)
    {
        var erroreCorso = await ControllaCorsoAsync(corsoId);
        if (erroreCorso != null)
        {
            return erroreCorso;
        }
        if (!await db.Utenti.AnyAsync(u => u.UtenteId == dipendenteId && u.Ruolo == "Dipendente"))
        {
            return BadRequest(new { errore = "Il dipendente scelto non esiste." });
        }
        if (dataScadenza < Oggi)
        {
            return BadRequest(new { errore = "La data di scadenza non può essere precedente a oggi." });
        }

        var doppione = await db.Assegnazioni.AnyAsync(a =>
            a.CorsoId == corsoId && a.DipendenteId == dipendenteId && a.Stato == "Assegnato"
            && a.AssegnazioneId != escludiId);
        if (doppione)
        {
            return Conflict(new { errore = "Il dipendente ha già questo corso assegnato." });
        }
        return null;
    }

    // Corso inesistente → 400, corso non attivo → 409.
    private async Task<IActionResult?> ControllaCorsoAsync(int corsoId)
    {
        var corso = await db.Corsi.FindAsync(corsoId);
        if (corso == null)
        {
            return BadRequest(new { errore = "Il corso scelto non esiste." });
        }
        if (!corso.Attivo)
        {
            return Conflict(new { errore = "Il corso non è attivo: riattivalo prima di assegnarlo." });
        }
        return null;
    }

    private Task<AssegnazioneResponse?> LeggiAsync(int id) =>
        db.Assegnazioni.Where(a => a.AssegnazioneId == id).Select(Proiezione).FirstOrDefaultAsync();

    // Da entità a risposta, tradotta da EF Core in una sola SELECT con le JOIN.
    private static readonly Expression<Func<AssegnazioneCorso, AssegnazioneResponse>> Proiezione = a => new AssegnazioneResponse
    {
        AssegnazioneId = a.AssegnazioneId,
        DataAssegnazione = a.DataAssegnazione,
        DataScadenza = a.DataScadenza,
        Stato = a.Stato,
        DataCompletamento = a.DataCompletamento,
        MotivoAnnullamento = a.MotivoAnnullamento,
        CorsoId = a.CorsoId,
        Titolo = a.Corso.Titolo,
        CategoriaId = a.Corso.CategoriaId,
        Categoria = a.Corso.Categoria.Nome,
        DurataOre = a.Corso.DurataOre,
        Obbligatorio = a.Corso.Obbligatorio,
        CorsoAttivo = a.Corso.Attivo,
        Descrizione = a.Corso.Descrizione,
        DipendenteId = a.DipendenteId,
        Nome = a.Dipendente.Nome,
        Cognome = a.Dipendente.Cognome
    };
}

