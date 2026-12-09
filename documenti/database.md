# Progettazione database

PostgreSQL 17 in Docker, accesso con Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3: la versione 11 richiede .NET 11).
Schema e seed sono definiti in `src/AcademyApp.Api/Data/AcademyDbContext.cs` e creati tramite migratione.

## Avvio

| Cosa              | Valore                                                          |
| ----------------- | --------------------------------------------------------------- |
| Compose           | `db/compose.yaml`, progetto `academy`, container `academy-db`   |
| Connessione       | `localhost:5434`, database / utente / password: `academy-db`    |
| Connection string | `ConnectionStrings:AcademyDb` in `appsettings.Development.json` |

```bash
cd db && docker compose up -d                 # avvia Postgres
cd src/AcademyApp.Api && dotnet ef database update   # crea tabelle e seed (dotnet-ef è nel manifest locale)
```

Per ripartire da zero: `docker compose down -v` (cancella il volume), poi di nuovo `up -d` e `database update`.

## Relazioni

```text
categorie 1 ──── N corsi 1 ──── N assegnazioni_corsi N ──── 1 utenti (ruolo = Dipendente)
```

- Una categoria ha molti corsi, un corso ha una sola categoria.
- Un corso ha molte assegnazioni, un dipendente ha molte assegnazioni.
- Tutte le chiavi esterne sono `ON DELETE RESTRICT`: non si elimina una riga referenziata.

## Tabelle

### categorie

| Colonna      | Tipo        | Vincoli                     | Note                                                      |
| ------------ | ----------- | --------------------------- | --------------------------------------------------------- |
| categoria_id | integer     | PK, identity (parte da 100) | Gli id 1-5 sono del seed                                  |
| nome         | citext(100) | NOT NULL, UNIQUE            | `citext`: "Sicurezza" e "sicurezza" sono lo stesso valore |

### utenti

| Colonna       | Tipo         | Vincoli                                                | Note                                                                                              |
| ------------- | ------------ | ------------------------------------------------------ | ------------------------------------------------------------------------------------------------- |
| utente_id     | integer      | PK, identity (parte da 100)                            | Gli id 1-7 sono del seed                                                                          |
| nome          | varchar(100) | NOT NULL                                               |                                                                                                   |
| cognome       | varchar(100) | NOT NULL                                               |                                                                                                   |
| email         | citext(255)  | NOT NULL, UNIQUE                                       | Univoca senza distinzione maiuscole/minuscole. Il formato si controlla nel backend                |
| password_hash | text         | NOT NULL                                               | Hash BCrypt. Il limite di 100 caratteri vale per la password in chiaro e si controlla nel backend |
| ruolo         | varchar(20)  | NOT NULL, CHECK `ruolo IN ('Dipendente', 'Referente')` | I referenti esistono solo da seed                                                                 |

### corsi

| Colonna      | Tipo         | Vincoli                            | Note                                                                                                |
| ------------ | ------------ | ---------------------------------- | --------------------------------------------------------------------------------------------------- |
| corso_id     | integer      | PK, identity (parte da 100)        | Gli id 1-9 sono del seed                                                                            |
| titolo       | varchar(200) | NOT NULL                           | Non univoco                                                                                         |
| descrizione  | text         | NOT NULL                           | Obbligatoria per scelta (la traccia non lo dice)                                                    |
| categoria_id | integer      | NOT NULL, FK → categorie, RESTRICT |                                                                                                     |
| durata_ore   | integer      | NOT NULL, CHECK `durata_ore > 0`   | Ore intere                                                                                          |
| obbligatorio | boolean      | NOT NULL, default false            | Solo informativo                                                                                    |
| attivo       | boolean      | NOT NULL                           | true per i corsi nuovi (default nella classe C#, non nel db). Cambia con `/disattiva` e `/riattiva` |

### assegnazioni_corsi

| Colonna             | Tipo         | Vincoli                         | Note                                                   |
| ------------------- | ------------ | ------------------------------- | ------------------------------------------------------ |
| assegnazione_id     | integer      | PK, identity (parte da 100)     | Gli id 1-20 sono del seed                              |
| corso_id            | integer      | NOT NULL, FK → corsi, RESTRICT  |                                                        |
| dipendente_id       | integer      | NOT NULL, FK → utenti, RESTRICT | Che l'utente sia un Dipendente lo controlla il backend |
| data_assegnazione   | date         | NOT NULL                        | Messa dal backend = oggi                               |
| data_scadenza       | date         | NOT NULL                        | Scelta dal referente                                   |
| stato               | varchar(20)  | NOT NULL                        | Assegnato, Completato, Scaduto, Annullato              |
| data_completamento  | date         | NULL                            | Valorizzata da `/completa` = oggi                      |
| motivo_annullamento | varchar(500) | NULL                            | ➕ EXTRA: facoltativo su `/annulla`                    |

CHECK sulla tabella:

| Nome                                | Regola                                                                  |
| ----------------------------------- | ----------------------------------------------------------------------- |
| ck_assegnazioni_stato               | `stato IN ('Assegnato', 'Completato', 'Scaduto', 'Annullato')`          |
| ck_assegnazioni_scadenza            | `data_scadenza >= data_assegnazione`                                    |
| ck_assegnazioni_completamento       | `data_completamento IS NULL OR data_completamento >= data_assegnazione` |
| ck_assegnazioni_completato_con_data | `stato <> 'Completato' OR data_completamento IS NOT NULL`               |

## Regole: dove vengono controllate

I CHECK e le FK sono l'ultima difesa. Ogni regola va controllata prima nel backend, che risponde con il codice HTTP giusto (vedi `endpoints.md`).

| Regola                                                            | Nel db                    | Nel backend  |
| ----------------------------------------------------------------- | ------------------------- | ------------ |
| Email obbligatoria e univoca                                      | NOT NULL, UNIQUE (citext) | 400 / 409    |
| Formato email                                                     | —                         | 400          |
| Password non vuota, massimo 100 caratteri                         | — (nel db c'è l'hash)     | 400          |
| Titolo, descrizione, categoria del corso obbligatori              | NOT NULL, FK              | 400          |
| Durata > 0                                                        | CHECK                     | 400          |
| Stato tra i 4 previsti                                            | CHECK                     | 400 (filtri) |
| Scadenza non prima dell'assegnazione                              | CHECK                     | 400          |
| Completamento non prima dell'assegnazione                         | CHECK                     | 400          |
| Corso con assegnazioni non eliminabile                            | FK RESTRICT               | 409          |
| Corso non attivo non assegnabile                                  | —                         | 409          |
| Assegnazione solo a un utente Dipendente                          | —                         | 400          |
| Nessuna doppia assegnazione "Assegnato" stesso corso / dipendente | —                         | 409          |

## Stato "Scaduto"

- Lo stato è salvato nel db.
- Prima di leggere o modificare assegnazioni, e prima delle statistiche, il backend esegue sempre la stessa query:
  `UPDATE assegnazioni_corsi SET stato = 'Scaduto' WHERE stato = 'Assegnato' AND data_scadenza < CURRENT_DATE`
  Nel codice è il metodo `AggiornaScaduteAsync()` di `AcademyDbContext`.
- Un'assegnazione torna "Assegnato" solo se il referente la modifica con una nuova data di scadenza.

## Scostamenti dal modello dati suggerito

- **Tabella `categorie`**: nel modello della traccia `Categoria` è un campo testo di CorsoAcademy. Qui è una tabella a parte con nome univoco (`citext`) e il corso ha `categoria_id`. Così le statistiche per categoria non si spezzano per differenze di maiuscole o di battitura. La traccia permette di integrare il modello.
- **`Password` → `password_hash`**: nel db si salva solo l'hash BCrypt, mai la password in chiaro.
- **`motivo_annullamento`**: colonna aggiunta per l'extra "motivo annullamento".

## Scelte tecniche

- **`citext`** (estensione Postgres attivata nel `DbContext`) su `categorie.nome` e `utenti.email`: confronti e indici univoci senza distinzione maiuscole/minuscole. La login trova l'utente con l'email scritta in qualunque modo.
- **Identity che parte da 100**: il seed inserisce id espliciti (1, 2, 3...). Senza `HasIdentityOptions(startValue: 100)` il primo inserimento dalle API proverebbe a usare l'id 1 e andrebbe in errore di chiave duplicata.
- **Stati e ruoli come stringhe** con CHECK, non come enum: leggibili direttamente nel db e nelle risposte API.
- **Niente `HasDefaultValue` su `attivo`**: con un default `true` nel db, EF considera un `false` come "valore non impostato" e lo omette dall'INSERT, quindi il db mette `true`. Era successo ai corsi 7 e 9 del seed. Il default `true` sta nell'inizializzatore della classe (`Attivo = true`).
- **Date come `date`** (`DateOnly` in C#): nessun orario, la traccia ragiona solo per giorni.

## Seed

Dati coerenti al 7 dicembre 2026. Password `Password123!` per tutti (hash BCrypt fisso nel `DbContext`).

I conteggi per stato qui e in `avvio-e-test.md` valgono fino al 10 dicembre 2026. Dopo, le "Assegnato" del seed diventano "Scaduto" man mano che superano la scadenza, grazie all'aggiornamento automatico: dall'11 dicembre la 15, dal 16 la 11, dal 21 la 10, e così via.

### Utenti di test

| Id  | Nome          | Email                    | Ruolo      | Note                                          |
| --- | ------------- | ------------------------ | ---------- | --------------------------------------------- |
| 1   | Giulia Ferri  | giulia.ferri@azienda.it  | Referente  |                                               |
| 2   | Paolo Conti   | paolo.conti@azienda.it   | Referente  |                                               |
| 3   | Luca Moretti  | luca.moretti@azienda.it  | Dipendente |                                               |
| 4   | Sara Colombo  | sara.colombo@azienda.it  | Dipendente | Ha l'assegnazione aperta del corso non attivo |
| 5   | Andrea Ricci  | andrea.ricci@azienda.it  | Dipendente | Corso 1 scaduto e poi riassegnato             |
| 6   | Elena Galli   | elena.galli@azienda.it   | Dipendente |                                               |
| 7   | Davide Marino | davide.marino@azienda.it | Dipendente | Nessuna assegnazione: lista vuota             |

### Categorie

Sicurezza (1), Privacy e GDPR (2), Informatica (3), Soft skills (4), Lingue (5).

### Corsi

| Id  | Titolo                                     | Categoria      | Ore | Obbl. | Attivo | Caso di test                                                         |
| --- | ------------------------------------------ | -------------- | --- | ----- | ------ | -------------------------------------------------------------------- |
| 1   | Sicurezza sul lavoro - formazione generale | Sicurezza      | 4   | sì    | sì     |                                                                      |
| 2   | Antincendio - rischio basso                | Sicurezza      | 4   | sì    | sì     |                                                                      |
| 3   | GDPR per tutti i dipendenti                | Privacy e GDPR | 3   | sì    | sì     |                                                                      |
| 4   | Phishing e sicurezza informatica           | Informatica    | 2   | no    | sì     |                                                                      |
| 5   | Excel avanzato                             | Informatica    | 8   | no    | sì     |                                                                      |
| 6   | Comunicazione efficace                     | Soft skills    | 6   | no    | sì     |                                                                      |
| 7   | Gestione del tempo                         | Soft skills    | 4   | no    | no     | Con assegnazioni: non eliminabile, non assegnabile, non completabile |
| 8   | Primo soccorso aziendale                   | Sicurezza      | 12  | sì    | sì     | Senza assegnazioni: eliminabile                                      |
| 9   | Inglese business B1                        | Lingue         | 20  | no    | no     | Senza assegnazioni: da riattivare                                    |

### Assegnazioni

20 assegnazioni da settembre a dicembre 2026:

| Stato      | Quante | Casi di test                                                                                         |
| ---------- | ------ | ---------------------------------------------------------------------------------------------------- |
| Completato | 7      | Statistiche con percentuali diverse per mese e categoria                                             |
| Assegnato  | 8      | Due scadono il 10 e il 15 dicembre (filtro "in scadenza entro N giorni"); una è sul corso non attivo |
| Scaduto    | 3      | Non completabili, dettaglio non accessibile al dipendente                                            |
| Annullato  | 2      | Una con motivo e una senza; escluse dalle statistiche; eliminabili con la DELETE                     |
