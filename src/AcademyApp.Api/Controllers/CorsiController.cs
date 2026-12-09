using AcademyApp.Api.Data;
using AcademyApp.Api.Models;
using AcademyApp.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademyApp.Api.Controllers;

// Catalogo corsi: tutto riservato al referente (403 per il dipendente, che vede i corsi
// solo dentro le proprie assegnazioni).
// {id:int}: se l'id non è un intero la rotta non corrisponde e la risposta è 404.
[ApiController]
[Route("api/corsi")]
[Authorize(Roles = "Referente")]
public class CorsiController(AcademyDbContext db) : ControllerBase
{
    // GET /api/corsi?categoriaId=1&attivo=true: filtri facoltativi.
    // Un filtro non valido (es. attivo=boh) dà 400 dal model binding.
    [HttpGet]
    public async Task<IActionResult> GetCorsi(int? categoriaId, bool? attivo)
    {
        var query = db.Corsi.AsQueryable();
        if (categoriaId != null)
        {
            query = query.Where(c => c.CategoriaId == categoriaId);
        }
        if (attivo != null)
        {
            query = query.Where(c => c.Attivo == attivo);
        }

        var corsi = await query
            .OrderBy(c => c.Titolo)
            .Select(c => new CorsoResponse
            {
                CorsoId = c.CorsoId,
                Titolo = c.Titolo,
                Descrizione = c.Descrizione,
                CategoriaId = c.CategoriaId,
                Categoria = c.Categoria.Nome,
                DurataOre = c.DurataOre,
                Obbligatorio = c.Obbligatorio,
                Attivo = c.Attivo,
                NumeroAssegnazioni = c.Assegnazioni.Count
            })
            .ToListAsync();

        return Ok(corsi);
    }

    // GET /api/corsi/{id}: 404 se non esiste.
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCorso(int id)
    {
        var corso = await LeggiCorsoAsync(id);
        if (corso == null)
        {
            return NotFound(new { errore = "Corso non trovato." });
        }
        return Ok(corso);
    }

    // POST /api/corsi: 400 dati non validi (annotazioni del DTO) o categoria inesistente.
    [HttpPost]
    public async Task<IActionResult> CreaCorso(CorsoRequest request)
    {
        if (!await db.Categorie.AnyAsync(c => c.CategoriaId == request.CategoriaId))
        {
            return BadRequest(new { errore = "La categoria scelta non esiste." });
        }

        var corso = new CorsoAcademy
        {
            Titolo = request.Titolo.Trim(),
            Descrizione = request.Descrizione.Trim(),
            CategoriaId = request.CategoriaId,
            DurataOre = request.DurataOre,
            Obbligatorio = request.Obbligatorio,
            Attivo = true
        };
        db.Corsi.Add(corso);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, await LeggiCorsoAsync(corso.CorsoId));
    }

    // PUT /api/corsi/{id}: 404 se non esiste, 400 come la POST. "Attivo" non si tocca.
    // Si può modificare anche un corso con assegnazioni: le statistiche seguono i dati attuali.
    [HttpPut("{id:int}")]
    public async Task<IActionResult> ModificaCorso(int id, CorsoRequest request)
    {
        var corso = await db.Corsi.FindAsync(id);
        if (corso == null)
        {
            return NotFound(new { errore = "Corso non trovato." });
        }
        if (!await db.Categorie.AnyAsync(c => c.CategoriaId == request.CategoriaId))
        {
            return BadRequest(new { errore = "La categoria scelta non esiste." });
        }

        corso.Titolo = request.Titolo.Trim();
        corso.Descrizione = request.Descrizione.Trim();
        corso.CategoriaId = request.CategoriaId;
        corso.DurataOre = request.DurataOre;
        corso.Obbligatorio = request.Obbligatorio;
        await db.SaveChangesAsync();

        return Ok(await LeggiCorsoAsync(id));
    }

    // DELETE /api/corsi/{id}: 404 se non esiste, 409 se ha assegnazioni (in qualunque stato).
    // Il controllo si fa qui, prima della DELETE: la FK RESTRICT del db è solo l'ultima difesa.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> EliminaCorso(int id)
    {
        var corso = await db.Corsi.FindAsync(id);
        if (corso == null)
        {
            return NotFound(new { errore = "Corso non trovato." });
        }
        if (await db.Assegnazioni.AnyAsync(a => a.CorsoId == id))
        {
            return Conflict(new { errore = "Il corso ha assegnazioni collegate e non può essere eliminato: puoi disattivarlo." });
        }

        db.Corsi.Remove(corso);
        await db.SaveChangesAsync();
        return Ok();
    }

    // PUT /api/corsi/{id}/disattiva: idempotente, 200 anche se era già non attivo.
    [HttpPut("{id:int}/disattiva")]
    public Task<IActionResult> Disattiva(int id) => CambiaStatoAsync(id, false);

    // PUT /api/corsi/{id}/riattiva: idempotente, 200 anche se era già attivo.
    [HttpPut("{id:int}/riattiva")]
    public Task<IActionResult> Riattiva(int id) => CambiaStatoAsync(id, true);

    private async Task<IActionResult> CambiaStatoAsync(int id, bool attivo)
    {
        var corso = await db.Corsi.FindAsync(id);
        if (corso == null)
        {
            return NotFound(new { errore = "Corso non trovato." });
        }

        corso.Attivo = attivo;
        await db.SaveChangesAsync();
        return Ok(await LeggiCorsoAsync(id));
    }

    private Task<CorsoResponse?> LeggiCorsoAsync(int id) =>
        db.Corsi
            .Where(c => c.CorsoId == id)
            .Select(c => new CorsoResponse
            {
                CorsoId = c.CorsoId,
                Titolo = c.Titolo,
                Descrizione = c.Descrizione,
                CategoriaId = c.CategoriaId,
                Categoria = c.Categoria.Nome,
                DurataOre = c.DurataOre,
                Obbligatorio = c.Obbligatorio,
                Attivo = c.Attivo,
                NumeroAssegnazioni = c.Assegnazioni.Count
            })
            .FirstOrDefaultAsync();
}
