# Avvio dei servizi e test (API e interfaccia)

## Le porte

| Porta | Servizio | Chi la usa |
|-------|----------|------------|
| 5434 | PostgreSQL (container `academy-db`) | l'API e DBeaver |
| 7036 | API in HTTPS (`https://localhost:7036`) | REST Client, Postman, il Client Blazor |
| 5212 | API in HTTP (`http://localhost:5212`) | nessuno: rimanda alla 7036 (redirect 307) |
| 7137 | Client Blazor in HTTPS (`https://localhost:7137`) | il browser: è l'interfaccia dell'app |
| 5224 | Client Blazor in HTTP (`http://localhost:5224`) | alternativa alla 7137 |

Il Client chiama l'API sulla 7036 (indirizzo in `src/AcademyApp.Client/wwwroot/appsettings.json`). L'API accetta chiamate dal browser solo dalle origini in `Cors:Origini` di `src/AcademyApp.Api/appsettings.Development.json` (7137 e 5224): se cambi la porta del Client, va aggiornata anche lì.

Porte di altri progetti, da non usare qui: 5432 (Postgres predefinito, `app_permessi` e `builder` in DBeaver), 5433 (progetto permessi).

Dentro il container Postgres ascolta sulla 5432: `"5434:5432"` nel compose vuol dire "porta 5434 del Mac → porta 5432 del container". Da fuori si usa sempre la **5434**.

## Avvio, in ordine

Ogni passo dipende da quello prima: l'API senza database va in errore alla prima query, il Client e REST Client senza API danno "connection refused" (nel Client: "Impossibile contattare il server").

### 1. Docker Desktop

Apri l'app Docker Desktop e aspetta che dica "Engine running" (balena ferma in alto, nella barra dei menu).

Controllo da terminale:

```bash
docker info --format '{{.ServerVersion}}'    # stampa un numero di versione = Docker acceso
```

### 2. Database

```bash
cd ~/Repositories/SIMULAZIONE1/db
docker compose up -d
```

Controllo:

```bash
docker ps --filter name=academy-db           # STATUS deve essere "Up ..."
```

Le tabelle e i dati restano nel volume: non serve rifare niente le volte successive.

**Solo la prima volta su un computer nuovo** (progetto appena clonato) manca la configurazione locale dell'API, esclusa da git perché contiene la chiave JWT. Si crea copiando l'esempio e mettendo in `Jwt:Key` una chiave casuale di almeno 32 caratteri:

```bash
cd ~/Repositories/SIMULAZIONE1/src/AcademyApp.Api
cp appsettings.Development.example.json appsettings.Development.json
```

**Solo la prima volta, o dopo aver cancellato il volume** (`docker compose down -v`), bisogna ricreare tabelle e seed:

```bash
cd ~/Repositories/SIMULAZIONE1/src/AcademyApp.Api
dotnet ef database update
```

### 3. API

Da un terminale **dedicato** (resta occupato finché l'API gira):

```bash
cd ~/Repositories/SIMULAZIONE1
dotnet run --project src/AcademyApp.Api --launch-profile https
```

È pronta quando compare:

```text
Now listening on: https://localhost:7036
Now listening on: http://localhost:5212
```

Per fermarla: `Ctrl+C` in quel terminale.

Va **fermata e riavviata ogni volta che si modifica il codice** C#, altrimenti gira ancora la versione vecchia.

In alternativa, da Rider: apri `SIMULAZIONE1.slnx`, scegli la configurazione `AcademyApp.Api: https` in alto e premi ▶︎.

### 4. Client (interfaccia)

Da un **secondo** terminale dedicato (il primo è occupato dall'API):

```bash
cd ~/Repositories/SIMULAZIONE1
dotnet run --project src/AcademyApp.Client --launch-profile https
```

Apri il browser su **https://localhost:7137**. Il primo caricamento richiede qualche secondo (scarica l'app WebAssembly).

Anche il Client va fermato (`Ctrl+C`) e riavviato dopo ogni modifica, e dopo il riavvio va ricaricata la pagina del browser.

### 5. Test con REST Client

1. In VS Code installa l'estensione **REST Client** (Huachao Mao), una volta sola.
2. Apri `src/AcademyApp.Api/AcademyApp.Api.http`.
3. Sopra ogni richiesta c'è il link **Send Request**: cliccalo, la risposta si apre a destra.

## Test della login dall'interfaccia

Con API e Client avviati, su https://localhost:7137:

| # | Cosa fare | Cosa deve succedere |
|---|-----------|---------------------|
| 1 | Aprire https://localhost:7137 | si viene portati su `/login` (la dashboard è riservata) |
| 2 | Premere Accedi con i campi vuoti | sotto i campi: "L'email è obbligatoria." e "La password è obbligatoria." (nessuna chiamata all'API) |
| 3 | `giulia.ferri@azienda.it` + password sbagliata | riquadro rosso "Credenziali non valide." |
| 4 | `giulia.ferri@azienda.it` + `Password123!` | dashboard "Ciao, Giulia Ferri" con i numeri delle assegnazioni e i riquadri delle sezioni; in alto il menu, nome, "Referente Academy" e l'icona Esci |
| 5 | Ricaricare la pagina (`Cmd+R`) | si resta collegati (la sessione è nel localStorage del browser) |
| 6 | Scrivere a mano l'indirizzo `/login` | si torna alla dashboard: chi è collegato non rivede la login |
| 7 | Premere l'icona Esci (in alto a destra) | si torna alla login, la sessione è cancellata |
| 8 | `LUCA.MORETTI@azienda.it` + `Password123!` | dashboard da dipendente: "I miei corsi", etichetta "Dipendente" |
| 9 | Fermare l'API e provare ad accedere | riquadro rosso "Impossibile contattare il server. Controlla che l'API sia avviata." |
| 10 | Aprire un indirizzo che non esiste (es. `/pagina-a-caso`) | "Pagina non trovata" con il pulsante "Torna alla home" |

La sessione si vede in Chrome con `Cmd+Option+I` → Application → Local Storage → `https://localhost:7137` → chiave `academy.sessione`.

## Test della login con REST Client

Password di tutti gli utenti di test: `Password123!`. L'elenco completo degli utenti è in `database.md`.

Lancia le richieste del file `.http` in quest'ordine:

| # | Richiesta nel file `.http` | Risposta attesa |
|---|----------------------------|-----------------|
| 1 | Login referente | **200**, body con `token`, `utenteId` 1, `nome` Giulia, `ruolo` Referente |
| 2 | Login dipendente | **200**, `utenteId` 3, `ruolo` Dipendente |
| 3 | Email con maiuscole diverse | **200**: l'email non distingue maiuscole e minuscole |
| 4 | Password sbagliata | **401** `{"errore":"Credenziali non valide."}` |
| 5 | Email inesistente | **401**, stesso messaggio del caso 4 (non si rivela se l'email esiste) |
| 6 | Campi vuoti | **400** `{"errore":"L'email è obbligatoria. La password è obbligatoria."}` |
| 7 | Password mancante | **400** `{"errore":"La password è obbligatoria."}` |
| 8 | Senza token | **401** `{"errore":"Token mancante o non valido."}` |
| 9 | Con il token del referente | **200**: va lanciata **dopo** la richiesta 1, perché prende il token dalla sua risposta |

Per controllare cosa c'è dentro un token: copia il valore di `token` dalla risposta e incollalo su jwt.io. Devi trovare la claim `nameidentifier` (l'id) e `role` (il ruolo), e `exp` a 120 minuti dalla login. Va bene con i token di sviluppo, mai con token di produzione.

## Test della register (creazione di un dipendente)

Solo il referente crea utenti, e sempre con ruolo Dipendente. Ogni utente creato resta nel db: per ripetere una prova usa un'email nuova, oppure cancellalo da DBeaver (`DELETE FROM utenti WHERE email = '...'`).

**Dall'interfaccia**, collegati come `giulia.ferri@azienda.it`:

| # | Cosa fare | Cosa deve succedere |
|---|-----------|---------------------|
| 1 | Menu **Dipendenti** → pulsante **Nuovo dipendente** | si apre `/dipendenti/nuovo` |
| 2 | Premere **Crea dipendente** con i campi vuoti | sotto ogni campo il suo messaggio ("Il nome è obbligatorio." ecc.) |
| 3 | Email `anna.rossi` (senza @) | "L'email non è in un formato valido." |
| 4 | Anna / Rossi / `anna.rossi@azienda.it` / `Prova1` | messaggio verde "Dipendente Anna Rossi creato.", form svuotato |
| 5 | Di nuovo con `ANNA.ROSSI@azienda.it` | riquadro rosso "Esiste già un utente con questa email." |
| 6 | Esci e accedi come `anna.rossi@azienda.it` / `Prova1` | dashboard da dipendente: nel menu solo Home, I miei corsi, Statistiche |
| 7 | Da dipendente, scrivere a mano `/dipendenti/nuovo` | il form non compare, si torna alla dashboard (limite noto, sezione sotto) |

**Con REST Client**: sezione "REGISTER" del file `.http` (prima lancia le due login).

| Richiesta | Risposta attesa |
|-----------|-----------------|
| Referente crea un dipendente | **201** con utenteId, nome, cognome, email; nel db il ruolo è Dipendente anche se il body diceva Referente |
| Email già registrata (maiuscole diverse) | **409** "Esiste già un utente con questa email." |
| Email non valida | **400** "L'email non è in un formato valido." |
| Campi vuoti | **400** con l'elenco dei campi obbligatori |
| Dipendente prova a creare un utente | **403** "Operazione non consentita per il tuo ruolo." |
| Senza token | **401** |

Password: nessuna lunghezza minima (anche `1` va bene), massimo 100 caratteri (oltre → 400).

## Test dell'elenco dipendenti

**Dall'interfaccia**, collegati come `giulia.ferri@azienda.it`:

| # | Cosa fare | Cosa deve succedere |
|---|-----------|---------------------|
| 1 | Nella dashboard premere **Dipendenti** | si apre `/dipendenti` con "5 dipendenti": Colombo, Galli, Marino, Moretti, Ricci |
| 2 | Scrivere `mor` nella ricerca | resta solo Moretti |
| 3 | Scrivere `elena.galli` | resta solo Galli (la ricerca guarda anche l'email) |
| 4 | Scrivere `zzz` | "Nessun dipendente corrisponde alla ricerca." |
| 5 | **Nuovo dipendente** → creane uno → **Torna all'elenco** | il nuovo dipendente compare nell'elenco |
| 6 | Collegati come dipendente, scrivere a mano `/dipendenti` | la tabella non compare, si torna alla dashboard (limite noto, sezione sotto) |

**Con REST Client**: sezione "ELENCO DIPENDENTI" del file `.http`.

| Richiesta | Risposta attesa |
|-----------|-----------------|
| Referente | **200** con i 5 dipendenti (utenteId, nome, cognome, email), ordinati per cognome; nessun referente e nessuna password |
| Dipendente | **403** |
| Senza token | **401** |

## Test di categorie e catalogo corsi

Corsi del seed utili per le prove (elenco completo in `database.md`): **7 "Gestione del tempo"** non attivo e con assegnazioni (non si elimina), **8 "Primo soccorso aziendale"** attivo senza assegnazioni (si elimina), **9 "Inglese business B1"** non attivo senza assegnazioni (da riattivare).

**Dall'interfaccia**, collegati come `giulia.ferri@azienda.it`:

| # | Cosa fare | Cosa deve succedere |
|---|-----------|---------------------|
| 1 | Nella dashboard premere **Catalogo corsi** | `/corsi` con 9 corsi: titolo e descrizione, categoria, ore, obbligatorio, stato, numero di assegnazioni |
| 2 | Filtro **Stato = Non attivi** | 2 corsi: Gestione del tempo, Inglese business B1 |
| 3 | **Stato = Attivi** e **Categoria = Sicurezza** | 3 corsi |
| 4 | Passare sul cestino di "Gestione del tempo" | pulsante spento, suggerimento "Ha assegnazioni: non si può eliminare, puoi disattivarlo" |
| 5 | **Nuovo corso** → **Crea corso** a campi vuoti | messaggi sotto titolo, descrizione, categoria e durata |
| 6 | Compilare e salvare | si torna al catalogo con "Corso "..." creato.", il corso è Attivo |
| 7 | Matita sul nuovo corso → cambiare il titolo → **Salva modifiche** | "Corso "..." aggiornato." e titolo nuovo nel catalogo |
| 8 | Interruttore verde → poi grigio | stato "Non attivo" → di nuovo "Attivo" |
| 9 | Cestino sul nuovo corso → **Elimina** nella finestra di conferma | il corso sparisce |
| 10 | Aprire a mano `/corsi/999` | "Corso non trovato." |
| 11 | Collegati come dipendente, aprire a mano `/corsi` | il catalogo non compare, si torna alla dashboard (limite noto, sezione sotto) |

**Con REST Client**: sezioni "CATEGORIE" e "CORSI" del file `.http`. Lancia prima le login; "Crea corso" dà un nome alla risposta, così modifica, disattiva, riattiva ed elimina lavorano sul corso appena creato.

| Richiesta | Risposta attesa |
|-----------|-----------------|
| Categorie da dipendente | **200**, 5 categorie in ordine alfabetico |
| Tutti i corsi | **200**, 9 corsi con `numeroAssegnazioni` |
| `?categoriaId=1&attivo=true` | **200**, 3 corsi |
| `?attivo=boh` | **400** "Il valore 'boh' non è valido." |
| Corsi da dipendente | **403** |
| Dettaglio 7 / dettaglio 999 | **200** / **404** "Corso non trovato." |
| Crea corso / crea non valido / categoria 99 | **201** / **400** con i messaggi dei campi / **400** "La categoria scelta non esiste." |
| Modifica, disattiva, riattiva il corso creato | **200** (disattiva e riattiva anche se ripetute) |
| Elimina corso 7 | **409** "Il corso ha assegnazioni collegate e non può essere eliminato: puoi disattivarlo." |
| Elimina il corso creato | **200**, ripetuta **404** |

## Test delle assegnazioni (referente)

Il seed è "fotografato" al 7 dicembre 2026: i conteggi sotto valgono finché nessuna assegnazione "Assegnato" del seed supera la scadenza (la prima è la 15, che scade il 10/12/2026). Dopo, l'aggiornamento delle scadute la fa diventare "Scaduto", e i numeri cambiano di conseguenza.

**Dall'interfaccia**, collegati come `giulia.ferri@azienda.it`:

| # | Cosa fare | Cosa deve succedere |
|---|-----------|---------------------|
| 1 | Menu in alto (o riquadro della dashboard) → **Assegnazioni** | `/assegnazioni` con 20 assegnazioni ordinate per scadenza, date in formato `gg/mm/aaaa` |
| 2 | Filtro **Stato = Scaduto** | 3 righe |
| 3 | **Azzera filtri**, poi **Dipendente = Colombo Sara** | 4 righe |
| 4 | **In scadenza = Entro 7 giorni** | solo le "Assegnato" che scadono da oggi a 7 giorni |
| 5 | **Scadenza dal** `01/01/2027` **al** `31/01/2027` (si possono digitare o scegliere dal calendario) | 5 righe |
| 6 | Guardare le azioni | completata: nessuna; annullata: solo cestino; assegnata o scaduta: matita e "Annulla" |
| 7 | **Nuova assegnazione** → **Assegna** a vuoto | "Scegli un corso." |
| 8 | Aprire il menu Corso | solo i 7 corsi attivi (mancano Gestione del tempo e Inglese) |
| 9 | Corso "Primo soccorso aziendale", Dipendenti **Moretti Luca** e **Colombo Sara**, scadenza tra qualche giorno → **Assegna** | si torna all'elenco con "Corso assegnato a 2 dipendenti.", 22 righe |
| 10 | Rifare la stessa assegnazione con **Moretti Luca** e **Galli Elena** | errore "Hanno già questo corso assegnato: Luca Moretti." e **nessuna** riga inserita, neanche per Elena (tutto o niente) |
| 11 | Matita sull'assegnazione scaduta di Ricci Andrea (Phishing) | form precompilato con chip "Scaduto" |
| 12 | **Salva modifiche** senza cambiare la data (30/11/2026) | "La data di scadenza non può essere precedente a oggi." |
| 13 | Data futura → **Salva modifiche** | "Assegnazione aggiornata.", la riga torna "Assegnato" |
| 14 | Aprire a mano `/assegnazioni/1` (completata) | "Un'assegnazione completata o annullata non si può modificare." |
| 15 | "Annulla" sulla nuova assegnazione di Sara, motivo "Prova", conferma | stato "Annullato" con il motivo sotto |
| 16 | Cestino sulla stessa riga → **Elimina** | dopo la conferma la riga sparisce |

Con un solo dipendente scelto il Client usa `POST /api/assegnazioni-corsi`, con più dipendenti la massiva.

**Con REST Client**: sezione "ASSEGNAZIONI" del file `.http`. Lancia prima le due login. "Assegna il corso 8 a Luca" dà un nome alla risposta, così "Luca completa l'assegnazione appena creata" lavora su quella.

| Richiesta | Risposta attesa |
|-----------|-----------------|
| Tutte / `?stato=Scaduto` / `?dipendenteId=4` / scadenze di gennaio 2027 | **200**: 20 / 3 / 4 / 5 righe |
| `?stato=boh` | **400** "Lo stato deve essere Assegnato, Completato, Scaduto o Annullato." |
| Dipendente con `?dipendenteId=4` | **200** con le 6 di Luca: il filtro viene ignorato |
| Dipendente apre la sua (11) / quella di Sara (12) | **200** con la descrizione del corso / **404** |
| Referente apre la scaduta 3 | **200** (il dipendente Andrea avrebbe **409** "Il corso è scaduto e non è più accessibile.") |
| Assegna corso 8 a Luca / di nuovo | **201** con stato "Assegnato" e dataAssegnazione di oggi / **409** "Il dipendente ha già questo corso assegnato." |
| Corso non attivo (7) / scadenza nel passato | **409** / **400** |
| Massiva a Sara e Davide | **201** con le 2 assegnazioni create |
| Massiva con chi ha già il corso | **409** con i nomi e `dipendentiIds`, nessuna riga inserita |
| Massiva con id 1 (referente) e 999 | **400** "Questi id non corrispondono a dipendenti: 1, 999." |
| Modifica la scaduta 13 | **200**, stato di nuovo "Assegnato", dataAssegnazione invariata |
| Modifica la completata 1 | **409** |
| Luca completa l'assegnazione creata | **200** con dataCompletamento di oggi; ripetuta **409** "Il corso è già stato completato." |
| Luca completa la 10 (di Sara) / il referente completa | **404** / **403** |
| Annulla la completata 1 / annulla la 20 con motivo | **409** / **200** con `motivoAnnullamento` |
| Elimina la 11 (non annullata) / la 5 (annullata) | **409** "Si possono eliminare solo le assegnazioni annullate: prima annullala." / **200** |

Queste richieste cambiano il db (la 20 resta annullata, la 5 sparisce): per ripartire dal seed vedi "Riportare il database al seed".

## Test dei corsi assegnati (dipendente)

**Dall'interfaccia**:

| # | Collegati come | Cosa fare | Cosa deve succedere |
|---|----------------|-----------|---------------------|
| 1 | `sara.colombo@azienda.it` | dashboard | pulsanti "I miei corsi" e "Le mie statistiche"; nel menu niente Corsi, Assegnazioni, Dipendenti |
| 2 | Sara | **I miei corsi** | 4 corsi, solo i suoi, senza filtro Dipendente |
| 3 | Sara | riga "Antincendio" (scaduta) | pulsante "Apri" spento: "Corso scaduto: non più accessibile" |
| 4 | Sara | riga "Gestione del tempo" (corso disattivato) | "Completa" spento: "Corso non più attivo: non si può completare" |
| 5 | Sara | aprire a mano `/miei-corsi/7` (la sua scaduta) | "Il corso è scaduto e non è più accessibile." |
| 6 | `luca.moretti@azienda.it` | **I miei corsi**, filtro **Stato = Completato** | solo i completati |
| 7 | Luca | sotto la scadenza delle "Assegnato" vicine | avviso arancione "tra N giorni" (o "scade oggi") |
| 8 | Luca | "Apri" su un corso assegnato | dettaglio con descrizione, date e pulsante "Segna come completato" |
| 9 | Luca | **Segna come completato** | "Corso completato.", stato "Completato" e data di completamento |
| 10 | Luca | aprire a mano `/miei-corsi/12` (di Sara) | "Assegnazione non trovata." |

## Test delle statistiche

**Dall'interfaccia**:

| # | Collegati come | Cosa fare | Cosa deve succedere |
|---|----------------|-----------|---------------------|
| 1 | referente | **Statistiche** | "Statistiche Academy": una riga per mese e categoria (mesi scritti in italiano), barra della percentuale e riga **Totale** |
| 2 | referente | **Dal mese** `10/2026` **Al mese** `11/2026` | solo ottobre e novembre (5 righe con il seed) |
| 3 | referente | **Dipendente = Moretti Luca** | solo le sue assegnazioni |
| 4 | dipendente | **Le mie statistiche** | stessa tabella, solo sulle sue assegnazioni, senza filtro Dipendente |

Con il seed, senza filtri: settembre 2026 Sicurezza = 3 assegnazioni, 2 completate, 1 scaduta, 66,67 %. Le annullate non contano.

**Con REST Client**: sezione "STATISTICHE" del file `.http`.

| Richiesta | Risposta attesa |
|-----------|-----------------|
| Academy, tutto il periodo | **200**, 9 righe con il seed |
| `?da=2026-10&a=2026-11&categoriaId=3` | **200**, solo Informatica di ottobre e novembre |
| `?da=11-2026` | **400** "Il mese 'da' deve essere nel formato AAAA-MM." |
| `?da=2030-01` | **200** con `[]` (nessun dato non è un errore) |
| Academy da dipendente / personali da referente | **403** / **403** |
| Personali di Luca | **200**, solo le sue |

## Riportare il database al seed

Le prove creano, modificano ed eliminano righe. Per tornare esattamente ai dati di partenza, con l'**API ferma** (tiene aperte delle connessioni al db):

```bash
cd ~/Repositories/SIMULAZIONE1/src/AcademyApp.Api
dotnet ef database drop --force
dotnet ef database update
```

Il db viene cancellato e ricreato dalla migration, con tabelle, vincoli e seed. Gli id nuovi ripartono da 100.

## Accesso con il ruolo sbagliato

Cosa succede se, collegati come dipendente, si apre un URL riservato al referente (es. `/corsi`). Si può provare con le pagine del referente (`/dipendenti`, `/dipendenti/nuovo`, `/corsi`, `/assegnazioni`, `/assegnazioni/nuova`) e, al contrario, da referente con quelle del dipendente (`/miei-corsi`).

**Nel Client (pagine)**: le pagine del referente hanno `@attribute [Authorize(Roles = "Referente")]`, quindi a un dipendente la pagina non viene mostrata. Il blocco `<NotAuthorized>` di `App.razor` però manda sempre alla login, e la login rimanda chi è già collegato alla dashboard: il dipendente si ritrova sulla dashboard **senza un messaggio** che spieghi perché.

⚠️ Limite noto, lasciato così per scelta (progetto personale, non va in produzione). La correzione, se servisse: in `<NotAuthorized>` distinguere "non collegato" (→ login) da "collegato con ruolo sbagliato" (→ messaggio "Accesso non consentito" con un pulsante per tornare alla dashboard).

**Nell'API (protezione vera)**: il blocco del Client è solo estetico, un dipendente potrebbe chiamare l'API direttamente (REST Client, Postman, console del browser). Ogni endpoint del referente ha `[Authorize(Roles = "Referente")]` (e `/completa` e `/statistiche/personali` hanno `Roles = "Dipendente"`): con il token di un dipendente l'API risponde **403** `{"errore":"Operazione non consentita per il tuo ruolo."}`, qualunque strumento si usi. È quello che chiede la traccia: non basta nascondere un pulsante, il backend deve impedire l'operazione. Il meccanismo è già attivo e verificato dai test del middleware.

Come provarlo:

| Collegati come | Cosa fare | Risultato atteso |
|----------------|-----------|------------------|
| dipendente (`luca.moretti@azienda.it`) | aprire `https://localhost:7137/corsi` nel browser | niente catalogo: si torna alla dashboard (limite noto sopra) |
| dipendente | `GET https://localhost:7036/api/corsi` da REST Client, con il token della login dipendente | **403** |
| referente (`giulia.ferri@azienda.it`) | le stesse due prove | catalogo visibile, **200** |

## Se qualcosa non va

| Sintomo | Causa | Soluzione |
|---------|-------|-----------|
| `connection refused` su 7036 | API non avviata, o avviata dopo la richiesta | passo 3, aspetta "Now listening on" |
| `connection refused` su 5434 (DBeaver o log dell'API) | container fermo o Docker spento | passi 1 e 2 |
| DBeaver dice `localhost:5432 refused` | lo script è collegato a un'altra connessione | apri un SQL editor sulla connessione `academy-db` |
| `404` sulla login | gira una versione vecchia dell'API | `Ctrl+C` e riavvia l'API |
| `Address already in use` all'avvio | un'altra istanza dell'API o del Client sta già usando la porta | chiudi l'altra istanza (`Ctrl+C` nel suo terminale), poi riavvia |
| nel Client "Impossibile contattare il server" con l'API accesa | API vecchia senza CORS, oppure Client su una porta non in `Cors:Origini` | riavvia l'API; controlla le porte |
| il browser segnala la pagina come non sicura | certificato di sviluppo non attendibile | `dotnet dev-certs https --trust`, poi riavvia il browser |
| `307 Temporary Redirect` | usato `http://localhost:5212` | usa `https://localhost:7036` |
| errore di certificato SSL | certificato di sviluppo .NET non considerato attendibile | `dotnet dev-certs https --trust`, una volta sola |
| `dotnet run` dà decine di errori `CS0234` | lanciato da una cartella senza il progetto API | usa `--project src/AcademyApp.Api` dalla cartella principale |
| il token della richiesta 9 non viene trovato | la richiesta 1 non è stata lanciata (o l'API è stata riavviata) | rilancia "Login referente", poi la 9 |
| `401` con il token, dopo un po' | il token è scaduto (120 minuti) | rilancia la login |

## Spegnere tutto

```bash
# nel terminale del Client e in quello dell'API
Ctrl+C

# database (i dati restano nel volume)
cd ~/Repositories/SIMULAZIONE1/db
docker compose stop
```

`docker compose down -v` invece **cancella** il volume: al riavvio serve di nuovo `dotnet ef database update`.
