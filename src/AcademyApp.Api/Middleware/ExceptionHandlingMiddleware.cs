using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AcademyApp.Api.Middleware;

// Avvolge tutta la pipeline: qualunque eccezione non gestita (controller, EF Core, ...)
// risale fino a qui e diventa una risposta JSON { errore: "..." } invece di uno stack trace.
//
// Le violazioni di vincoli del db (UNIQUE, FK, CHECK) sono una rete di sicurezza:
// i controlli veri li fa il backend prima della query (vedi documenti/database.md).
// Se qualcosa sfugge, qui si restituisce almeno un codice sensato invece di un 500.
//
// Va registrato per PRIMO in Program.cs.
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            _logger.LogWarning(ex, "Vincolo del db violato ({SqlState}) per {Method} {Path}",
                pg.SqlState, context.Request.Method, context.Request.Path);

            switch (pg.SqlState)
            {
                case PostgresErrorCodes.UniqueViolation:
                    await ScriviErrore(context, StatusCodes.Status409Conflict, "Esiste già un elemento con questi dati.");
                    break;
                case PostgresErrorCodes.ForeignKeyViolation:
                    await ScriviErrore(context, StatusCodes.Status409Conflict, "Operazione non consentita: l'elemento è collegato ad altri dati.");
                    break;
                case PostgresErrorCodes.CheckViolation:
                    await ScriviErrore(context, StatusCodes.Status400BadRequest, "Dati non validi.");
                    break;
                default:
                    await ScriviErrore(context, StatusCodes.Status500InternalServerError, "Si è verificato un errore interno.");
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Eccezione non gestita per {Method} {Path}",
                context.Request.Method, context.Request.Path);

            // Messaggio generico: ex.Message può contenere nomi di tabelle o query.
            // Il dettaglio resta solo nel log.
            await ScriviErrore(context, StatusCodes.Status500InternalServerError, "Si è verificato un errore interno.");
        }
    }

    private static async Task ScriviErrore(HttpContext context, int statusCode, string messaggio)
    {
        // Se la risposta è già partita non si può più cambiare lo status code.
        if (context.Response.HasStarted)
        {
            return;
        }

        // Niente Response.Clear(): cancellerebbe anche gli header CORS, e il browser
        // mostrerebbe un errore CORS invece del messaggio.
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { errore = messaggio });
    }
}
