using System.Text;
using AcademyApp.Api.Data;
using AcademyApp.Api.Middleware;
using AcademyApp.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers(options =>
    {
        // Messaggi del model binding in italiano: es. ?attivo=boh o ?categoriaId=abc.
        var messaggi = options.ModelBindingMessageProvider;
        messaggi.SetAttemptedValueIsInvalidAccessor((valore, campo) => $"Il valore '{valore}' non è valido per {campo}.");
        messaggi.SetNonPropertyAttemptedValueIsInvalidAccessor(valore => $"Il valore '{valore}' non è valido.");
        messaggi.SetValueIsInvalidAccessor(valore => $"Il valore '{valore}' non è valido.");
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // [ApiController] risponde da solo 400 quando le annotazioni dei DTO ([Required], ...)
        // non sono rispettate. Qui il 400 diventa { errore: "..." } come tutti gli altri errori.
        options.InvalidModelStateResponseFactory = context =>
        {
            var conErrori = context.ModelState.Where(e => e.Value!.Errors.Count > 0).ToList();

            // Chiave "" o "$...": body assente o JSON non leggibile (messaggi del framework, in inglese).
            if (conErrori.Any(e => e.Key == "" || e.Key.StartsWith('$')))
            {
                return new BadRequestObjectResult(new { errore = "Il corpo della richiesta non è valido." });
            }

            var messaggi = conErrori.SelectMany(e => e.Value!.Errors).Select(err => err.ErrorMessage);
            return new BadRequestObjectResult(new { errore = string.Join(" ", messaggi) });
        };
    });
builder.Services.AddScoped<TokenService>();

// CORS: il Client Blazor gira su un'altra porta, quindi il browser blocca le chiamate
// all'API se l'API non dichiara che quell'origine è ammessa (Cors:Origini in appsettings).
var originiClient = builder.Configuration.GetSection("Cors:Origini").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy("Client", policy =>
        policy.WithOrigins(originiClient).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddDbContext<AcademyDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AcademyDb")));

// Autenticazione JWT: legge "Authorization: Bearer <token>", verifica firma e scadenza
// e popola User con le claim del token (id in NameIdentifier, ruolo in Role).
var chiaveJwt = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Manca Jwt:Key nella configurazione.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chiaveJwt)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        // Di default 401 e 403 hanno il corpo vuoto: qui diventano { errore: "..." }
        // come tutti gli altri errori, così il frontend mostra sempre un messaggio.
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { errore = "Token mancante o non valido." });
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { errore = "Operazione non consentita per il tuo ruolo." });
            }
        };
    });
builder.Services.AddAuthorization();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
// L'ordine conta: l'ExceptionHandling deve avvolgere tutto il resto.
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Pagine del Client: su Render il Dockerfile mette il Client pubblicato in wwwroot,
// così sito e API stanno allo stesso indirizzo. In locale wwwroot non c'è e non cambia niente.
var tipiFile = new FileExtensionContentTypeProvider();
tipiFile.Mappings[".dat"] = "application/octet-stream"; // dati ICU di Blazor (date e numeri in italiano)
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = tipiFile });

// Prima dell'autenticazione: anche le risposte 401/403 devono avere gli header CORS,
// altrimenti il browser nasconde il messaggio d'errore al Client.
app.UseCors("Client");

app.UseAuthentication();
app.UseAuthorization();

// Tutti i controller richiedono il token per default.
// Unica eccezione: la login, con [AllowAnonymous] sulla action.
app.MapControllers().RequireAuthorization();

// Indirizzi del Client come /corsi o /miei-corsi/5: non sono file, quindi si risponde con
// index.html e la pagina la sceglie Blazor. Esclusi gli indirizzi /api/..., che restano 404 se
// non esistono (es. /api/corsi/abc).
app.MapFallbackToFile("{*percorso:nonfile:regex(^(?!api\\b))}", "index.html");

app.Run();
