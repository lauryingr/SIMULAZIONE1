# CLAUDE.md

Linee guida di comportamento per ridurre gli errori di programmazione più comuni degli LLM. Da integrare, se necessario, con le istruzioni specifiche del progetto.

**Compromesso:** queste linee guida privilegiano la cautela rispetto alla velocità. Per le attività banali, usa il buon senso.

## 1. Pensa prima di scrivere codice

**Non dare nulla per scontato. Non nascondere i dubbi. Fai emergere i compromessi.**

Prima di implementare:

- Dichiara esplicitamente le tue assunzioni. Se hai dubbi, chiedi.
- Se esistono più interpretazioni, presentale: non sceglierne una in silenzio.
- Se esiste un approccio più semplice, dillo. Quando è giustificato, obietta.
- Se qualcosa non è chiaro, fermati. Spiega cosa ti confonde. Chiedi.

## 2. Prima di tutto la semplicità

**Il minimo codice che risolve il problema. Niente di speculativo.**

- Nessuna funzionalità oltre a quelle richieste.
- Nessuna astrazione per codice usato una sola volta.
- Nessuna "flessibilità" o "configurabilità" che non sia stata richiesta.
- Nessuna gestione degli errori per scenari impossibili.
- Se scrivi 200 righe e ne basterebbero 50, riscrivilo.
- Evitare lo zucchero sintattico che è più difficile da leggere per un umano.

Chiediti: "Un ingegnere senior direbbe che è troppo complicato?" Se sì, semplifica.

## 3. Modifiche chirurgiche

**Tocca solo ciò che è indispensabile. Ripulisci solo il disordine che hai creato tu.**

Quando modifichi codice esistente:

- Non "migliorare" il codice, i commenti o la formattazione adiacenti.
- Non fare refactoring di ciò che non è rotto.
- Rispetta lo stile esistente, anche se tu faresti diversamente.
- Se noti del codice morto non correlato, segnalalo, ma non eliminarlo.

Quando le tue modifiche lasciano elementi orfani:

- Rimuovi import, variabili e funzioni che le TUE modifiche hanno reso inutilizzati.
- Non rimuovere il codice morto preesistente, a meno che non ti venga chiesto.

La verifica: ogni riga modificata deve essere riconducibile direttamente alla richiesta dell'utente.

## 4. Esecuzione guidata dagli obiettivi

**Definisci i criteri di successo. Itera finché non sono verificati.**

Trasforma le attività in obiettivi verificabili:

- "Aggiungi la validazione" → "Scrivi test per gli input non validi, poi falli passare"
- "Correggi il bug" → "Scrivi un test che lo riproduca, poi fallo passare"
- "Fai il refactoring di X" → "Assicurati che i test passino sia prima sia dopo"

Per le attività in più passaggi, esponi un breve piano:

```
1. [Passaggio] → verifica: [controllo]
2. [Passaggio] → verifica: [controllo]
3. [Passaggio] → verifica: [controllo]
```

Criteri di successo solidi ti permettono di iterare in autonomia. Criteri deboli ("fallo funzionare") richiedono continui chiarimenti.

## 5. Progetto: simulazione d'esame "Academy aziendale"

**Documenti** (in `documenti/`)

- `Prova_03_Academy_Aziendale_Percorsi_Formativi_Interni.pdf`: la traccia.
- `endpoints.md`: progettazione delle API (regole, codici HTTP, scostamenti, extra).
- `database.md`: schema, vincoli, seed e utenti di test.
- `query-endpoint.md`: le query SQL di ogni endpoint, da tradurre in EF Core.
- `avvio-e-test.md`: porte, ordine di avvio dei servizi, prove di ogni funzione (interfaccia e REST Client), come riportare il db al seed, problemi comuni.

Nella cartella principale `README.md`: presentazione, funzionalità per ruolo, stack, come clonare e avviare (anche da Rider e VS Code), avvio rapido, credenziali di test, pagine, elenco API, regole principali, scostamenti, limite noto.

**Stack**

- Frontend: Blazor WebAssembly standalone (C#), rendering client-side come chiede la traccia, con la libreria di componenti MudBlazor.
- Backend: ASP.NET Core Web API con controller (C#), progetto separato dal frontend, con CORS abilitato per l'origine del frontend.
- Database: PostgreSQL 17 in Docker (solo il db, `db/compose.yaml`, progetto Compose `academy`), accesso con Entity Framework Core, schema e seed tramite migration.
- Autenticazione: JWT integrato di ASP.NET (`AddJwtBearer`), con id (`ClaimTypes.NameIdentifier`) e ruolo (`ClaimTypes.Role`) nel token. Ruoli con `[Authorize(Roles = "...")]` sulle action.
- Strumenti: REST Client di VS Code (file `src/AcademyApp.Api/AcademyApp.Api.http`, apribile anche da Rider) o Postman per testare le API, DBeaver per consultare il database (`localhost:5434`, database / utente / password `academy-db`).

**Struttura**

```text
SIMULAZIONE1/
├── CLAUDE.md
├── README.md                  presentazione, avvio rapido, credenziali, pagine, API, regole
├── .gitignore                 bin, obj, IDE, .DS_Store
├── Dockerfile                 immagine per Render: API + Client pubblicato in wwwroot (porta 8080)
├── .dockerignore              esclude bin e obj dalla build Docker
├── SIMULAZIONE1.slnx         solution (Api, Shared, Client)
├── dotnet-tools.json          dotnet-ef locale (versione 10.0.3)
├── db/compose.yaml            Postgres 17, porta 5434
├── documenti/
├── src/AcademyApp.Shared/      DTO usati da Api e Client (Dtos: Login, Register, Utente, Categoria, Corso, Assegnazione, AssegnazioneMassiva, AnnullaAssegnazione, Statistica, Errore)
├── src/AcademyApp.Client/      Blazor WASM + MudBlazor 9 (https://localhost:7137)
│   ├── Services/SessioneAuthStateProvider.cs   sessione nel localStorage, chi è collegato e con che ruolo
│   ├── Services/AuthService.cs                 login / logout verso l'API
│   ├── Services/UtentiService.cs               register ed elenco dipendenti verso l'API
│   ├── Services/CorsiService.cs                categorie e corsi verso l'API
│   ├── Services/AssegnazioniService.cs         assegnazioni (e FiltriAssegnazioni) verso l'API
│   ├── Services/StatisticheService.cs          statistiche academy e personali
│   ├── Services/RisposteApi.cs                 InviaAsync / InviaSenzaDatiAsync e messaggi d'errore comuni (usalo nei nuovi servizi)
│   ├── Services/ConversioniData.cs             DateTime? (MudDatePicker) <-> DateOnly? (API)
│   ├── Components/RedirectToLogin.razor        pagine [Authorize] senza login → /login
│   ├── Components/StatoAssegnazione.razor      chip colorato dello stato
│   ├── Components/AnnullaDialog.razor          finestra "annulla" con motivo facoltativo
│   ├── Layout/MainLayout.razor                 tema MudBlazor (colori, font Inter, angoli) e barra in alto: menu per ruolo con la voce attiva, utente, Esci
│   ├── wwwroot/css/app.css                     stili propri in fondo al file (barra, login, riquadri della dashboard)
│   ├── Pages/Login.razor, Pages/Home.razor     login a due pannelli; dashboard con i numeri delle assegnazioni e i riquadri per ruolo
│   ├── Pages/Dipendenti.razor                  /dipendenti, elenco con ricerca, solo referente
│   ├── Pages/NuovoDipendente.razor             /dipendenti/nuovo, solo referente
│   ├── Pages/Corsi.razor                       /corsi, catalogo con filtri e azioni, solo referente
│   ├── Pages/CorsoForm.razor                   /corsi/nuovo e /corsi/{id}, solo referente
│   ├── Pages/Assegnazioni.razor                /assegnazioni, elenco con filtri, annulla, elimina, solo referente
│   ├── Pages/AssegnazioneForm.razor            /assegnazioni/nuova (uno o più dipendenti) e /assegnazioni/{id}, solo referente
│   ├── Pages/MieiCorsi.razor                   /miei-corsi, corsi del dipendente con filtri e "Completa"
│   ├── Pages/MioCorso.razor                    /miei-corsi/{id}, dettaglio con descrizione e "Completa"
│   ├── Pages/Statistiche.razor                 /statistiche, academy (referente) o personali (dipendente)
│   ├── Pages/NotFound.razor                    indirizzo inesistente → "Pagina non trovata" (NotFoundPage in App.razor)
│   ├── wwwroot/appsettings.json                ApiBaseUrl (locale)
│   └── wwwroot/appsettings.Production.json     ApiBaseUrl dell'API su Render (solo nel sito pubblicato)
└── src/AcademyApp.Api/
    ├── Data/AcademyDbContext.cs    tabelle, vincoli, seed, AggiornaScaduteAsync()
    ├── Models/                     Categoria, Utente, CorsoAcademy, AssegnazioneCorso
    ├── Controllers/UtentiController.cs   login, register, elenco dipendenti
    ├── Controllers/CategorieController.cs
    ├── Controllers/CorsiController.cs    catalogo: elenco, dettaglio, crea, modifica, elimina, disattiva, riattiva
    ├── Controllers/AssegnazioniController.cs   elenco, dettaglio, crea, massiva, modifica, completa, annulla, elimina
    ├── Controllers/StatisticheController.cs    academy e personali
    ├── Services/TokenService.cs          genera il JWT
    ├── Middleware/ExceptionHandlingMiddleware.cs
    ├── AcademyApp.Api.http               richieste di prova per REST Client
    ├── Migrations/
    └── Program.cs
```

**Regole tecniche già decise**

- Pacchetti bloccati alla 10.x (`Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3, `Microsoft.AspNetCore.Authentication.JwtBearer` 10.\*): le versioni 11 richiedono .NET 11.
- `app.MapControllers().RequireAuthorization()`: tutto protetto per default, unica eccezione la login con `[AllowAnonymous]`.
- Messaggi del model binding in italiano (`ModelBindingMessageProvider` in `Program.cs`): un filtro come `?attivo=boh` dà 400 "Il valore 'boh' non è valido."
- Rotte con id: `{id:int}`, così un id non intero dà 404.
- I 400 di validazione dei DTO (annotazioni come `[Required]`) rispondono `{ errore: "..." }` grazie a `InvalidModelStateResponseFactory` in `Program.cs`; body assente o JSON rotto → "Il corpo della richiesta non è valido."
- I DTO stanno in `AcademyApp.Shared`, con messaggi di validazione in italiano: li riusa il Client nei form.
- CORS: l'API ammette solo le origini in `Cors:Origini` (`appsettings.Development.json`); `UseCors` sta prima di `UseAuthentication`, così anche 401/403 hanno gli header CORS. Il middleware delle eccezioni non usa `Response.Clear()`, che li cancellerebbe.
- Su Render l'API serve anche il Client: il `Dockerfile` pubblica il Client in `wwwroot`, `Program.cs` usa `UseDefaultFiles` / `UseStaticFiles` (con `.dat` per i dati ICU di Blazor) e `MapFallbackToFile` con una regex che esclude `/api`, così gli indirizzi `/api/...` inesistenti restano 404 (o 405) invece di diventare `index.html`. In locale `wwwroot` non c'è e non cambia niente.
- Nei test che creano dati (utenti, corsi...) Claude cancella poi le righe create, così il db resta uguale al seed.
- Client: le pagine riservate hanno `@attribute [Authorize]` (o `[Authorize(Roles = "Referente")]`); il ruolo si legge da `context.User.IsInRole(...)` in `<AuthorizeView>`. Il token viene aggiunto a ogni chiamata da `SessioneAuthStateProvider` (header di default dell'HttpClient).
- 401 e 403 rispondono `{ errore: "..." }` (eventi `OnChallenge` / `OnForbidden`), come tutti gli altri errori.
- `ExceptionHandlingMiddleware` è il primo della pipeline: eccezione generica → 500 senza dettagli; violazione UNIQUE / FK → 409, CHECK → 400. È una rete di sicurezza, non sostituisce i controlli nel backend.
- La chiave JWT (`Jwt:Key`) e la connection string stanno in `appsettings.Development.json`, che è nel repository (pubblico su GitHub, `lauryingr/SIMULAZIONE1`) per scelta di Laura: il prof deve poter clonare e provare senza configurare niente. È una chiave di solo sviluppo, da non riusare altrove.
- Prima di ogni endpoint che legge o modifica assegnazioni si esegue l'aggiornamento delle scadute (`query-endpoint.md`, sezione 0, con l'elenco degli endpoint: annulla ed elimina non ne hanno bisogno): `await db.AggiornaScaduteAsync()`.
- Date calcolate da un valore scelto dall'utente (`AddDays`, `AddMonths`) possono superare l'anno 9999 e dare 500: si limita il valore (`Math.Min` per `inScadenzaEntroGiorni`) o si evita il calcolo (ultimo giorno del mese con `DateTime.DaysInMonth` nelle statistiche).
- L'id dell'utente collegato si legge con `User.FindFirstValue(ClaimTypes.NameIdentifier)`; il dipendente vede solo le sue assegnazioni (filtro nella query, quindi 404 su quelle degli altri).
- Client in italiano (`CultureInfo` it-IT in `Program.cs`: calendario, "novembre 2026", "66,67"). Le date verso l'API si scrivono sempre con `CultureInfo.InvariantCulture` (`yyyy-MM-dd`, `yyyy-MM`).
- MudBlazor 9: `MudSelect` multipla con `@bind-SelectedValues` su `IReadOnlyCollection<T>`; `MudDatePicker` lavora con `DateTime?` (convertire con `ConversioniData`) e non ha `Dense`. Un `MudButton` con `Href=""` non diventa un link: per la home si usa `Href="/"`.
- Grafica: colori e font si cambiano nel `MudTheme` di `MainLayout.razor` (primario indaco `#4F46E5`); i filtri usano `Margin="Margin.Dense"` (`Dense` da solo non riduce l'altezza dei campi).
- Per riportare il db al seed: API ferma, poi `dotnet ef database drop --force` e `dotnet ef database update` (vedi `avvio-e-test.md`).
- Nel `DbContext` niente `HasDefaultValue` su proprietà `bool` che il seed imposta a `false` (vedi `database.md`).
- Ogni compose di Laura deve avere `name:` in cima: le cartelle si chiamano tutte `db/` e senza nome i progetti Compose si sovrascrivono.

**Stato**

- Avvio (vedi `documenti/avvio-e-test.md`): API con `dotnet run --project src/AcademyApp.Api --launch-profile https` (https://localhost:7036), Client con `dotnet run --project src/AcademyApp.Client --launch-profile https` (https://localhost:7137).
- Fatto: tutte le funzioni della traccia e tutte le casistiche extra di `endpoints.md` (21 endpoint ✅), con le pagine del Client per i due ruoli.
  - Progettazione API e db, database con seed, autenticazione JWT e middleware delle eccezioni (13 test d'integrazione), login (12 casi), UI di login e dashboard (Chrome pilotato).
  - Register con pagina (12 casi API, 10 nel browser), elenco dipendenti con pagina (3 + 9), categorie e catalogo corsi con pagine (29 + 18).
  - Assegnazioni (65 casi API, compreso l'aggiornamento delle scadute) e statistiche (19 casi, risultati uguali alla query SQL di `query-endpoint.md`), con le pagine del referente e del dipendente (48 controlli nel browser).
  - Tutte le 68 richieste del file `.http` danno il codice scritto nel loro titolo. File `WeatherForecast` del template eliminati, `README.md` completo.
  - Verifica finale (9 dicembre 2026), con il db al seed:
    - compilazione senza avvisi; 68/68 richieste `.http`; 39 casi limite (token manomesso, CORS, filtri, ciclo annulla/elimina);
    - statistiche uguali alla query SQL in 6 combinazioni di filtri;
    - 44 controlli nel browser per referente e dipendente, senza errori in console.
    - Corretti due 500 da overflow delle date (`?inScadenzaEntroGiorni=99999999`, `?a=9999-12`) e la pagina NotFound del template, ancora in inglese.
- Da fare: niente di obbligatorio. Limite noto e lasciato così per scelta: accesso con il ruolo sbagliato nel Client (vedi `avvio-e-test.md`).
- In corso (16 dicembre 2026): pubblicazione su Render per la demo al prof (piano Free), con un solo Web Service Docker che serve API e Client: https://simulazione1.onrender.com.
  - Db: copia del db locale su Render Postgres 18, fatta il 14 dicembre con `pg_dump` (26 assegnazioni: il db locale ha 6 righe in più delle 20 del seed).
  - Scelta di Laura: niente Static Site separato, il Client pubblicato sta nel `wwwroot` dell'API (vedi regole tecniche). Pagine e API hanno la stessa origine, quindi online il CORS non serve.
  - Variabili d'ambiente: `ConnectionStrings__AcademyDb` (con `Gss Encryption Mode=Disable`), `Jwt__Key` nuova, `Jwt__ScadenzaMinuti` (senza vale 0 e il token scade subito), `TZ=Europe/Rome` (il container è in UTC e `DateTime.Today` sbaglierebbe giorno). `Cors__Origini__0` non c'è e non serve.
  - Client: `wwwroot/appsettings.Production.json` punta a https://simulazione1.onrender.com; `dotnet run` in locale non lo legge (ambiente Development) e resta su `localhost:7036`.
  - Verificato in locale con l'immagine Docker (16 dicembre): pagine e file di Blazor con i content type giusti; `/api/corsi/abc` e `/api/nonesiste` ancora 404, metodo sbagliato 405; in Chrome headless login e pagine (anche ricaricate dall'indirizzo) per referente e dipendente, console senza errori (solo `favicon.ico` 404, che c'era già).
  - Il deploy automatico del servizio sembra spento (i push del 16 non hanno creato deploy): dopo un push serve "Manual Deploy → Deploy latest commit".
  - Restano: deploy dell'ultimo commit su Render e verifica online, poi README e `avvio-e-test.md`.

**Modo di lavorare**

- Di norma il codice lo scrive Laura: Claude guida, spiega e verifica. Claude scrive codice solo quando Laura lo chiede esplicitamente e lo verifica prima di consegnarlo.
- Prima si implementa il minimo richiesto dalla traccia. Gli scostamenti vanno in "Scostamenti dalla traccia" con la motivazione, le idee in più in "Casistiche extra".
- Ogni regola e validazione della traccia va controllata nel backend con il codice HTTP giusto, anche se esiste già un vincolo nel db.
- Dopo ogni passo si aggiornano questo file e i documenti in `documenti/`.

---

**Queste linee guida stanno funzionando se:** nei diff ci sono meno modifiche non necessarie, si riscrive meno a causa di soluzioni troppo complicate e le domande di chiarimento arrivano prima dell'implementazione anziché dopo gli errori.
