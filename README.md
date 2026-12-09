# Academy aziendale: percorsi formativi interni

Applicazione web full stack per gestire i corsi di formazione interni di un'azienda.

- Il **referente Academy** gestisce il catalogo dei corsi, li assegna ai dipendenti con una data di scadenza, segue lo stato delle assegnazioni e consulta le statistiche di completamento.
- Il **dipendente** vede i corsi che gli sono stati assegnati, ne apre il dettaglio e li segna come completati.

Simulazione d'esame: la traccia è in [`documenti/Prova_03_Academy_Aziendale_Percorsi_Formativi_Interni.pdf`](documenti/Prova_03_Academy_Aziendale_Percorsi_Formativi_Interni.pdf).

## Funzionalità

**Referente Academy**

- Catalogo corsi: elenco con filtri per categoria e stato, creazione, modifica, disattivazione e riattivazione ➕. Un corso con assegnazioni non si elimina, si disattiva.
- Assegnazioni:
  - elenco con filtri per stato, categoria, corso, dipendente, intervallo di scadenza e "in scadenza entro N giorni";
  - nuova assegnazione a uno o più dipendenti insieme ➕, con la regola "tutto o niente";
  - modifica: un'assegnazione scaduta torna "Assegnato" con una nuova scadenza;
  - annullamento con motivo facoltativo ➕, eliminazione delle sole annullate.
- Dipendenti: elenco con ricerca e creazione di nuovi utenti, sempre con ruolo Dipendente.
- Statistiche per mese e categoria: assegnazioni, completamenti, scaduti, in corso e percentuale di completamento, con filtri su periodo, categoria e dipendente.

**Dipendente**

- I miei corsi: elenco con filtri per stato, categoria e scadenza vicina, con l'avviso "tra N giorni".
- Dettaglio del corso con la descrizione e il pulsante "Segna come completato". Un corso scaduto non si apre più, e un corso disattivato dal referente non si può completare.
- Le mie statistiche ➕: la stessa tabella del referente, calcolata solo sulle proprie assegnazioni.

**Per tutti**: login con JWT, dashboard con i numeri delle proprie assegnazioni (in corso, in scadenza a 7 giorni, scadute, completate), menu diverso per ruolo.

➕ = casistica extra, non richiesta dalla traccia (elenco in [`documenti/endpoints.md`](documenti/endpoints.md)).

## Stack

| Parte | Tecnologia |
|-------|------------|
| Frontend | Blazor WebAssembly standalone (rendering client-side) con MudBlazor 9 |
| Backend | ASP.NET Core Web API (.NET 10) con controller, progetto separato dal frontend |
| Autenticazione | JWT (`AddJwtBearer`) con id e ruolo nel token, `[Authorize(Roles = ...)]` sulle action |
| Database | PostgreSQL 17 in Docker, accesso con Entity Framework Core (Npgsql) |
| Schema e dati di prova | Migration di EF Core (`dotnet ef database update`) |

## Struttura

```text
SIMULAZIONE1/
├── db/compose.yaml              PostgreSQL 17 (porta 5434)
├── documenti/                   traccia, progettazione API e db, query SQL, guida di avvio e test
├── src/AcademyApp.Api/          Web API: controller, DbContext con vincoli e seed, migration, middleware degli errori
│   └── AcademyApp.Api.http      richieste di prova per REST Client (VS Code) o Rider
├── src/AcademyApp.Client/       Blazor WebAssembly: pagine, servizi verso l'API, layout e tema
├── src/AcademyApp.Shared/       DTO con le annotazioni di validazione, usati da API e Client
└── SIMULAZIONE1.slnx            solution con i tre progetti
```

## Requisiti

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker Desktop
- Certificato HTTPS di sviluppo considerato attendibile, una volta sola: `dotnet dev-certs https --trust`
- Facoltativi: VS Code con l'estensione REST Client (oppure Rider o Postman) per provare le API, DBeaver per consultare il database

## Clonare il progetto

```bash
git clone https://github.com/lauryingr/SIMULAZIONE1.git
cd SIMULAZIONE1
```

Cosa deve fare chi clona:

1. Avere Docker Desktop acceso e il .NET 10 SDK installato. Una volta sola: `dotnet dev-certs https --trust`.
2. `cd db && docker compose up -d && cd ..`
3. `dotnet tool restore`, poi `dotnet ef database update --project src/AcademyApp.Api`: crea le tabelle e inserisce i dati di prova.
4. Avviare API e Client come nell'[Avvio rapido](#avvio-rapido), passi 3 e 4, oppure dall'editor come spiegato qui sotto.

Non serve configurare altro: la configurazione dell'API è già nel repository.

### Da Rider

1. **File → Open** e scegli `SIMULAZIONE1.slnx`. Rider scarica da solo i pacchetti NuGet.
2. Apri il terminale integrato (**View → Tool Windows → Terminal**) e lancia i comandi dei passi 2 e 3.
3. In alto a destra, nel menu delle configurazioni, scegli `AcademyApp.Api: https` e premi ▶︎. Aspetta che nella console compaia "Now listening on".
4. Scegli `AcademyApp.Client: https` e premi ▶︎. Le due configurazioni possono restare avviate insieme. Se il browser non si apre da solo, vai su https://localhost:7137.
5. Per provare le API apri `src/AcademyApp.Api/AcademyApp.Api.http` e premi ▶︎ accanto a una richiesta. Il file è scritto per REST Client di VS Code: se Rider non riconosce il token preso dalla login (`{{loginReferente.response.body.token}}`) e la richiesta dà 401, sostituisci la variabile con il token copiato dalla risposta della login.

### Da VS Code

1. **File → Open Folder** e scegli la cartella `SIMULAZIONE1`.
2. Installa le estensioni **C# Dev Kit** (Microsoft) e **REST Client** (Huachao Mao).
3. Apri il terminale (**Terminal → New Terminal**) e lancia i comandi dei passi 2 e 3.
4. Nello stesso terminale avvia l'API: `dotnet run --project src/AcademyApp.Api --launch-profile https`. Aspetta "Now listening on".
5. Apri un secondo terminale (il **+** nel pannello del terminale) e avvia il Client: `dotnet run --project src/AcademyApp.Client --launch-profile https`. Poi apri https://localhost:7137.
6. Per provare le API apri `src/AcademyApp.Api/AcademyApp.Api.http`: sopra ogni richiesta c'è **Send Request**. Lancia prima le due login, le altre richieste prendono il token dalla loro risposta.

## Avvio rapido

Dalla cartella del progetto:

```bash
# 1. database (con Docker Desktop acceso)
cd db && docker compose up -d && cd ..

# 2. solo la prima volta: tabelle e dati di prova
dotnet tool restore
dotnet ef database update --project src/AcademyApp.Api

# 3. API, in un terminale dedicato (https://localhost:7036)
dotnet run --project src/AcademyApp.Api --launch-profile https

# 4. Client, in un secondo terminale (https://localhost:7137)
dotnet run --project src/AcademyApp.Client --launch-profile https
```

Poi apri **https://localhost:7137**.

Prima di aprire il Client, l'API deve essere in ascolto ("Now listening on"), altrimenti compare "Impossibile contattare il server". La guida completa con porte, problemi comuni e prove passo per passo è in [`documenti/avvio-e-test.md`](documenti/avvio-e-test.md).

La configurazione dell'API (connection string, origini CORS, chiave JWT) è già nel repository, in `src/AcademyApp.Api/appsettings.Development.json`: dopo il clone non serve configurare niente. La chiave JWT è pubblica di proposito, per poter provare il progetto subito: va bene solo in sviluppo, in locale, e non va mai riusata altrove.

| Porta | Servizio |
|-------|----------|
| 5434 | PostgreSQL (container `academy-db`; database, utente e password: `academy-db`) |
| 7036 | API (HTTPS) |
| 7137 | Client (HTTPS) |

## Credenziali di test

Password di tutti gli utenti: **`Password123!`**

| Utente | Email | Ruolo | Utile per provare |
|--------|-------|-------|-------------------|
| Giulia Ferri | `giulia.ferri@azienda.it` | Referente Academy | tutte le funzioni del referente |
| Paolo Conti | `paolo.conti@azienda.it` | Referente Academy | |
| Luca Moretti | `luca.moretti@azienda.it` | Dipendente | un corso in scadenza da completare, quattro già completati |
| Sara Colombo | `sara.colombo@azienda.it` | Dipendente | un corso scaduto e un corso disattivato, entrambi non completabili |
| Andrea Ricci | `andrea.ricci@azienda.it` | Dipendente | lo stesso corso scaduto e poi riassegnato |
| Elena Galli | `elena.galli@azienda.it` | Dipendente | |
| Davide Marino | `davide.marino@azienda.it` | Dipendente | nessuna assegnazione: elenco vuoto |

Il seed contiene 5 categorie, 9 corsi (due non attivi) e 20 assegnazioni in tutti gli stati, da settembre a dicembre 2026. Il dettaglio è in [`documenti/database.md`](documenti/database.md).

## Pagine

| Ruolo | Pagina | Indirizzo |
|-------|--------|-----------|
| tutti | Login | `/login` |
| tutti | Dashboard | `/` |
| tutti | Statistiche (Academy per il referente, personali per il dipendente) | `/statistiche` |
| Referente | Catalogo corsi, nuovo corso, modifica | `/corsi`, `/corsi/nuovo`, `/corsi/{id}` |
| Referente | Assegnazioni, nuova assegnazione, modifica | `/assegnazioni`, `/assegnazioni/nuova`, `/assegnazioni/{id}` |
| Referente | Dipendenti, nuovo dipendente | `/dipendenti`, `/dipendenti/nuovo` |
| Dipendente | I miei corsi, dettaglio di un corso | `/miei-corsi`, `/miei-corsi/{id}` |

Un indirizzo che non esiste mostra "Pagina non trovata".

## API

Tutte le API richiedono il token JWT (`Authorization: Bearer ...`), tranne la login. Gli errori hanno sempre la forma `{ "errore": "messaggio" }`: 400 dati non validi, 401 token mancante o non valido, 403 ruolo non autorizzato, 404 non trovato, 409 conflitto con le regole.

| Metodo | URL | Chi |
|--------|-----|-----|
| POST | `/api/utenti/login` | pubblica |
| POST | `/api/utenti/register` | referente |
| GET | `/api/utenti/dipendenti` | referente |
| GET | `/api/categorie` | tutti |
| GET, POST | `/api/corsi` | referente |
| GET, PUT, DELETE | `/api/corsi/{id}` | referente |
| PUT | `/api/corsi/{id}/disattiva`, `/api/corsi/{id}/riattiva` ➕ | referente |
| GET | `/api/assegnazioni-corsi`, `/api/assegnazioni-corsi/{id}` | tutti (il dipendente vede solo le sue) |
| POST | `/api/assegnazioni-corsi`, `/api/assegnazioni-corsi/massiva` ➕ | referente |
| PUT | `/api/assegnazioni-corsi/{id}` | referente |
| PUT | `/api/assegnazioni-corsi/{id}/completa` | dipendente |
| PUT | `/api/assegnazioni-corsi/{id}/annulla` | referente |
| DELETE | `/api/assegnazioni-corsi/{id}` | referente |
| GET | `/api/statistiche/academy` | referente |
| GET | `/api/statistiche/personali` ➕ | dipendente |

Regole, filtri e codici di ogni endpoint sono in [`documenti/endpoints.md`](documenti/endpoints.md); la query SQL corrispondente è in [`documenti/query-endpoint.md`](documenti/query-endpoint.md).

## Regole principali

- Ogni regola della traccia è controllata nel backend con il codice HTTP giusto, anche quando esiste già un vincolo nel database. Il Client spegne i pulsanti non utilizzabili, ma la protezione vera è nell'API.
- **Stato "Scaduto"**: un'assegnazione "Assegnato" con la scadenza passata diventa "Scaduto". Lo fa l'API prima di ogni lettura o modifica delle assegnazioni e prima delle statistiche. Un corso scaduto non si completa e il dipendente non ne apre più il dettaglio.
- Si completa solo un'assegnazione "Assegnato" di un corso attivo, e solo il dipendente a cui appartiene.
- Un corso non attivo non si assegna. Un corso con assegnazioni non si elimina.
- Lo stesso corso non si assegna due volte allo stesso dipendente finché la prima assegnazione è "Assegnato".
- Assegnazione a più dipendenti: se anche uno solo non va bene, non viene inserito nulla e la risposta dice chi ha causato l'errore.
- Si elimina solo un'assegnazione già annullata. Le annullate non contano nelle statistiche.

## Provare le API

Il file [`src/AcademyApp.Api/AcademyApp.Api.http`](src/AcademyApp.Api/AcademyApp.Api.http) contiene 68 richieste, ognuna con il codice HTTP atteso nel titolo. Si apre con REST Client in VS Code oppure con Rider: si lanciano prima le due login, le altre richieste prendono il token dalla loro risposta. Le prove dall'interfaccia, pagina per pagina, sono in [`documenti/avvio-e-test.md`](documenti/avvio-e-test.md).

## Riportare il database ai dati di prova

Le prove creano, modificano ed eliminano righe. Per tornare al seed, con l'API ferma:

```bash
dotnet ef database drop --force --project src/AcademyApp.Api
dotnet ef database update --project src/AcademyApp.Api
```

## Scostamenti dalla traccia

- **Tabella `categorie`** al posto del campo testo `Categoria` nel corso, con nome univoco senza distinzione tra maiuscole e minuscole: "Sicurezza" e "sicurezza" non diventano due gruppi nelle statistiche.
- **`GET /api/utenti/dipendenti`**: endpoint aggiunto per il caso d'uso "visualizzare l'elenco dei dipendenti".
- Nel database si salva solo l'hash BCrypt della password.

Motivazioni ed extra: [`documenti/endpoints.md`](documenti/endpoints.md) e [`documenti/database.md`](documenti/database.md).

## Limite noto

Se un dipendente scrive a mano l'indirizzo di una pagina del referente (per esempio `/corsi`), la pagina non viene mostrata, ma l'app lo riporta alla dashboard senza un messaggio che spieghi perché. È lasciato così per scelta. I dati restano comunque protetti: con il token di un dipendente l'API risponde 403. Dettagli e possibile correzione in [`documenti/avvio-e-test.md`](documenti/avvio-e-test.md).

## Documenti

| File | Contenuto |
|------|-----------|
| [`documenti/endpoints.md`](documenti/endpoints.md) | progettazione delle API: regole, codici HTTP, scostamenti, extra |
| [`documenti/database.md`](documenti/database.md) | schema, vincoli, dove si controlla ogni regola, seed |
| [`documenti/query-endpoint.md`](documenti/query-endpoint.md) | la query SQL di ogni endpoint, tradotta poi in EF Core |
| [`documenti/avvio-e-test.md`](documenti/avvio-e-test.md) | porte, ordine di avvio, prove dall'interfaccia e da REST Client, problemi comuni |
