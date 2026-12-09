using AcademyApp.Api.Data;
using AcademyApp.Api.Models;
using AcademyApp.Api.Services;
using AcademyApp.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademyApp.Api.Controllers;

[ApiController]
[Route("api/utenti")]
public class UtentiController(AcademyDbContext db, TokenService tokenService) : ControllerBase
{
    // POST /api/utenti/login: unica API pubblica.
    // 400 email o password mancanti (lo gestisce [ApiController] con le annotazioni del DTO)
    // 401 email inesistente o password errata, stesso messaggio per non dare indizi
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        // email è citext: trova l'utente anche con maiuscole diverse.
        var utente = await db.Utenti.FirstOrDefaultAsync(u => u.Email == request.Email);

        if (utente == null || !BCrypt.Net.BCrypt.Verify(request.Password, utente.PasswordHash))
        {
            return Unauthorized(new { errore = "Credenziali non valide." });
        }

        return Ok(new LoginResponse
        {
            Token = tokenService.GeneraToken(utente),
            UtenteId = utente.UtenteId,
            Nome = utente.Nome,
            Cognome = utente.Cognome,
            Ruolo = utente.Ruolo
        });
    }

    // POST /api/utenti/register: solo il referente crea utenti, sempre con ruolo "Dipendente".
    // 401 token mancante (lo gestisce l'autenticazione), 403 non referente ([Authorize(Roles)])
    // 400 campi mancanti, email non valida, password oltre 100 caratteri (annotazioni del DTO)
    // 409 email già registrata
    [HttpPost("register")]
    [Authorize(Roles = "Referente")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        // Gli spazi all'inizio e alla fine non fanno parte del dato.
        var email = request.Email.Trim();

        // email è citext: "Mario@..." e "mario@..." sono la stessa email.
        if (await db.Utenti.AnyAsync(u => u.Email == email))
        {
            return Conflict(new { errore = "Esiste già un utente con questa email." });
        }

        var utente = new Utente
        {
            Nome = request.Nome.Trim(),
            Cognome = request.Cognome.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Ruolo = "Dipendente"
        };
        db.Utenti.Add(utente);
        await db.SaveChangesAsync();

        // 201 senza token: il nuovo dipendente farà la sua login.
        return StatusCode(StatusCodes.Status201Created, new UtenteResponse
        {
            UtenteId = utente.UtenteId,
            Nome = utente.Nome,
            Cognome = utente.Cognome,
            Email = utente.Email
        });
    }

    // GET /api/utenti/dipendenti: elenco dei dipendenti, solo per il referente.
    // Serve alla pagina Dipendenti, al form di assegnazione e al filtro per dipendente.
    // 401 token mancante, 403 non referente
    [HttpGet("dipendenti")]
    [Authorize(Roles = "Referente")]
    public async Task<IActionResult> GetDipendenti()
    {
        // Select su UtenteResponse: la password (hash) non esce mai dal db.
        var dipendenti = await db.Utenti
            .Where(u => u.Ruolo == "Dipendente")
            .OrderBy(u => u.Cognome)
            .ThenBy(u => u.Nome)
            .Select(u => new UtenteResponse
            {
                UtenteId = u.UtenteId,
                Nome = u.Nome,
                Cognome = u.Cognome,
                Email = u.Email
            })
            .ToListAsync();

        return Ok(dipendenti);
    }
}
