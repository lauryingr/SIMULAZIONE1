# Query SQL per gli endpoint

Le query che ogni endpoint di `endpoints.md` esegue sul db, scritte in SQL PostgreSQL.
Nel backend si scrivono con EF Core (LINQ): queste servono da riferimento per sapere **cosa** deve uscire dal db e **quali controlli** fare prima di scrivere.

Convenzioni:

- `:nome` è un parametro. I valori che arrivano dal client vanno passati come parametri, mai concatenati nella stringa SQL (SQL injection).
- `:dipendente_id` nelle query di lettura vale l'id del token se l'utente è un dipendente; per il referente vale il filtro `dipendenteId` oppure NULL (= tutti). È lo stesso trucco di `endpoints.md`.
- Un filtro opzionale si scrive `(:filtro IS NULL OR colonna = :filtro)`: se il client non lo manda, la condizione è sempre vera.
- "→ 404 / 409 / 400" accanto a un controllo indica la risposta dell'endpoint se il controllo fallisce.

## 0. Aggiornamento delle scadute

Eseguita **prima** di ogni endpoint che legge o modifica assegnazioni (liste, dettaglio, POST, massiva, PUT, completa, statistiche).
Va eseguita anche prima della POST e della massiva: altrimenti un'assegnazione "Assegnato" con scadenza già passata, non ancora aggiornata, bloccherebbe per errore la nuova assegnazione con un 409.

```sql
UPDATE assegnazioni_corsi
SET stato = 'Scaduto'
WHERE stato = 'Assegnato'
  AND data_scadenza < CURRENT_DATE;
```

Nel backend è `AcademyDbContext.AggiornaScaduteAsync()`: un `ExecuteUpdateAsync` di EF Core, che manda al db proprio questo UPDATE senza caricare le righe. La data di oggi la calcola il backend (`DateTime.Today`), come per gli altri controlli sulle date.

## 1. Utenti

### POST /api/utenti/login

```sql
SELECT utente_id, password_hash, ruolo
FROM utenti
WHERE email = :email;                 -- citext: trova l'utente anche con maiuscole diverse
```

- Nessuna riga → 401. La password si confronta nel backend con `BCrypt.Verify(password, password_hash)` → 401 se diversa.
- `utente_id` e `ruolo` finiscono nel token (`ClaimTypes.NameIdentifier`, `ClaimTypes.Role`).

### POST /api/utenti/register

```sql
-- email già usata? → 409
SELECT EXISTS (SELECT 1 FROM utenti WHERE email = :email);

INSERT INTO utenti (nome, cognome, email, password_hash, ruolo)
VALUES (:nome, :cognome, :email, :password_hash, 'Dipendente')
RETURNING utente_id;
```

`:password_hash` = `BCrypt.HashPassword(password)` calcolato nel backend. Il ruolo è fisso, non arriva dal body.

### GET /api/utenti/dipendenti

```sql
SELECT utente_id, nome, cognome, email      -- mai password_hash
FROM utenti
WHERE ruolo = 'Dipendente'
ORDER BY cognome, nome;
```

## 2. Categorie

### GET /api/categorie

```sql
SELECT categoria_id, nome
FROM categorie
ORDER BY nome;
```

## 3. Corsi

### GET /api/corsi

```sql
SELECT c.corso_id, c.titolo, c.descrizione, c.categoria_id, cat.nome AS categoria,
       c.durata_ore, c.obbligatorio, c.attivo,
       (SELECT count(*) FROM assegnazioni_corsi a WHERE a.corso_id = c.corso_id)
           AS numero_assegnazioni     -- > 0: la UI spegne "Elimina"
FROM corsi c
JOIN categorie cat ON cat.categoria_id = c.categoria_id
WHERE (:categoria_id IS NULL OR c.categoria_id = :categoria_id)
  AND (:attivo IS NULL OR c.attivo = :attivo)
ORDER BY c.titolo;
```

### GET /api/corsi/{id}

Stessa SELECT, con `WHERE c.corso_id = :id`. Nessuna riga → 404.

### POST /api/corsi

```sql
-- categoria esistente? → 400
SELECT EXISTS (SELECT 1 FROM categorie WHERE categoria_id = :categoria_id);

INSERT INTO corsi (titolo, descrizione, categoria_id, durata_ore, obbligatorio)
VALUES (:titolo, :descrizione, :categoria_id, :durata_ore, :obbligatorio)
RETURNING corso_id;                   -- attivo prende il default true
```

Titolo e descrizione non vuoti, durata > 0: controlli nel backend prima della query → 400.

### PUT /api/corsi/{id}

```sql
-- corso esistente? → 404
SELECT EXISTS (SELECT 1 FROM corsi WHERE corso_id = :id);
-- categoria esistente? → 400
SELECT EXISTS (SELECT 1 FROM categorie WHERE categoria_id = :categoria_id);

UPDATE corsi
SET titolo = :titolo, descrizione = :descrizione, categoria_id = :categoria_id,
    durata_ore = :durata_ore, obbligatorio = :obbligatorio
WHERE corso_id = :id;                 -- attivo non si tocca
```

### DELETE /api/corsi/{id}

```sql
-- corso esistente? → 404
SELECT EXISTS (SELECT 1 FROM corsi WHERE corso_id = :id);
-- ha assegnazioni (in qualunque stato)? → 409
SELECT EXISTS (SELECT 1 FROM assegnazioni_corsi WHERE corso_id = :id);

DELETE FROM corsi WHERE corso_id = :id;
```

### PUT /api/corsi/{id}/disattiva e /riattiva

```sql
UPDATE corsi SET attivo = false WHERE corso_id = :id;   -- /riattiva: attivo = true
```

0 righe aggiornate → 404. È idempotente da sola: Postgres conta la riga anche se `attivo` era già `false`, quindi un corso già disattivo dà comunque 1 riga → 200.

## 4. Assegnazioni

### GET /api/assegnazioni-corsi

Prima: aggiornamento delle scadute (sezione 0).

```sql
SELECT a.assegnazione_id, a.data_assegnazione, a.data_scadenza, a.stato,
       a.data_completamento, a.motivo_annullamento,
       c.corso_id, c.titolo, c.categoria_id, cat.nome AS categoria, c.durata_ore,
       c.obbligatorio, c.attivo AS corso_attivo, c.descrizione,
       u.utente_id AS dipendente_id, u.nome, u.cognome
FROM assegnazioni_corsi a
JOIN corsi c       ON c.corso_id = a.corso_id
JOIN categorie cat ON cat.categoria_id = c.categoria_id
JOIN utenti u      ON u.utente_id = a.dipendente_id
WHERE (:dipendente_id IS NULL OR a.dipendente_id = :dipendente_id)
  AND (:stato IS NULL OR a.stato = :stato)
  AND (:categoria_id IS NULL OR c.categoria_id = :categoria_id)
  AND (:corso_id IS NULL OR a.corso_id = :corso_id)
  AND (:scadenza_da IS NULL OR a.data_scadenza >= :scadenza_da)
  AND (:scadenza_a IS NULL OR a.data_scadenza <= :scadenza_a)
  AND (:entro_giorni IS NULL OR (a.stato = 'Assegnato'
       AND a.data_scadenza BETWEEN CURRENT_DATE AND CURRENT_DATE + :entro_giorni))
ORDER BY a.data_scadenza, a.assegnazione_id;
```

- Dipendente: `:dipendente_id` = id dal token, il filtro `dipendenteId` della query string si ignora.
- Stato fuori dai 4 previsti, date non valide, `scadenza_da > scadenza_a`, `entro_giorni <= 0` → 400 prima della query.
- `corso_attivo` serve alla UI per spegnere "Completa" sui corsi disattivati.
- In C# il limite `oggi + entro_giorni` si calcola con `Math.Min`: con un numero enorme di giorni `AddDays` andrebbe oltre l'anno 9999 e darebbe un 500 (in SQL il problema non c'è).

### GET /api/assegnazioni-corsi/{id}

Prima: aggiornamento delle scadute. Stessa SELECT della lista, con:

```sql
WHERE a.assegnazione_id = :id
  AND (:dipendente_id IS NULL OR a.dipendente_id = :dipendente_id)
```

Nessuna riga → 404 (anche se è di un altro dipendente). Dipendente e `stato = 'Scaduto'` → 409.

### POST /api/assegnazioni-corsi

Prima: aggiornamento delle scadute.

```sql
-- corso: nessuna riga → 400, attivo = false → 409
SELECT attivo FROM corsi WHERE corso_id = :corso_id;

-- l'utente esiste ed è un dipendente? → 400
SELECT EXISTS (SELECT 1 FROM utenti WHERE utente_id = :dipendente_id AND ruolo = 'Dipendente');

-- ha già lo stesso corso "Assegnato"? → 409
SELECT EXISTS (
    SELECT 1 FROM assegnazioni_corsi
    WHERE corso_id = :corso_id AND dipendente_id = :dipendente_id AND stato = 'Assegnato'
);

INSERT INTO assegnazioni_corsi (corso_id, dipendente_id, data_assegnazione, data_scadenza, stato)
VALUES (:corso_id, :dipendente_id, CURRENT_DATE, :data_scadenza, 'Assegnato')
RETURNING assegnazione_id;
```

`:data_scadenza >= CURRENT_DATE`: controllo nel backend → 400.

### POST /api/assegnazioni-corsi/massiva

Prima: aggiornamento delle scadute. `:dipendenti_ids` è un array di interi (`int[]`).

```sql
-- corso: come la POST singola (400 / 409)
SELECT attivo FROM corsi WHERE corso_id = :corso_id;

-- id che non sono dipendenti → 400, la risposta li elenca
SELECT id
FROM unnest(:dipendenti_ids) AS id
WHERE NOT EXISTS (SELECT 1 FROM utenti u WHERE u.utente_id = id AND u.ruolo = 'Dipendente');

-- dipendenti che hanno già il corso "Assegnato" → 409, la risposta li elenca
SELECT dipendente_id
FROM assegnazioni_corsi
WHERE corso_id = :corso_id AND stato = 'Assegnato' AND dipendente_id = ANY(:dipendenti_ids);

-- tutto ok: un'unica INSERT (DISTINCT evita doppioni se lo stesso id è nella lista due volte)
INSERT INTO assegnazioni_corsi (corso_id, dipendente_id, data_assegnazione, data_scadenza, stato)
SELECT DISTINCT :corso_id, id, CURRENT_DATE, :data_scadenza, 'Assegnato'
FROM unnest(:dipendenti_ids) AS id;
```

Controlli e INSERT dentro **una transazione**: tutto o niente.

### PUT /api/assegnazioni-corsi/{id}

Prima: aggiornamento delle scadute.

```sql
-- nessuna riga → 404; 'Completato' o 'Annullato' → 409
SELECT stato FROM assegnazioni_corsi WHERE assegnazione_id = :id;

-- corso e dipendente: stessi controlli della POST

-- doppione, escludendo l'assegnazione che si sta modificando → 409
SELECT EXISTS (
    SELECT 1 FROM assegnazioni_corsi
    WHERE corso_id = :corso_id AND dipendente_id = :dipendente_id
      AND stato = 'Assegnato' AND assegnazione_id <> :id
);

UPDATE assegnazioni_corsi
SET corso_id = :corso_id, dipendente_id = :dipendente_id,
    data_scadenza = :data_scadenza, stato = 'Assegnato'   -- una "Scaduta" torna "Assegnato"
WHERE assegnazione_id = :id;                              -- data_assegnazione non cambia
```

### PUT /api/assegnazioni-corsi/{id}/completa

Prima: aggiornamento delle scadute. `:dipendente_id` = id dal token.

```sql
-- nessuna riga → 404 (anche se è di un altro dipendente)
-- stato <> 'Assegnato' → 409; corso non attivo → 409
SELECT a.stato, c.attivo
FROM assegnazioni_corsi a
JOIN corsi c ON c.corso_id = a.corso_id
WHERE a.assegnazione_id = :id AND a.dipendente_id = :dipendente_id;

UPDATE assegnazioni_corsi
SET stato = 'Completato', data_completamento = CURRENT_DATE
WHERE assegnazione_id = :id;
```

### PUT /api/assegnazioni-corsi/{id}/annulla

```sql
-- nessuna riga → 404; 'Annullato' o 'Completato' → 409
SELECT stato FROM assegnazioni_corsi WHERE assegnazione_id = :id;

UPDATE assegnazioni_corsi
SET stato = 'Annullato', motivo_annullamento = :motivo   -- :motivo può essere NULL
WHERE assegnazione_id = :id;
```

### DELETE /api/assegnazioni-corsi/{id}

```sql
-- nessuna riga → 404; stato <> 'Annullato' → 409
SELECT stato FROM assegnazioni_corsi WHERE assegnazione_id = :id;

DELETE FROM assegnazioni_corsi WHERE assegnazione_id = :id;
```

## 5. Statistiche

### GET /api/statistiche/academy

Prima: aggiornamento delle scadute. `:mese_da` e `:mese_a` sono i filtri `da` e `a` (testo `AAAA-MM`).

```sql
SELECT to_char(a.data_assegnazione, 'YYYY-MM') AS mese,
       cat.nome AS categoria,
       count(*) AS numero_assegnazioni,
       count(*) FILTER (WHERE a.stato = 'Completato') AS numero_completamenti,
       count(*) FILTER (WHERE a.stato = 'Scaduto')    AS numero_scaduti,
       count(*) FILTER (WHERE a.stato = 'Assegnato')  AS numero_in_corso,
       round(100.0 * count(*) FILTER (WHERE a.stato = 'Completato') / count(*), 2)
           AS percentuale_completamento
FROM assegnazioni_corsi a
JOIN corsi c       ON c.corso_id = a.corso_id
JOIN categorie cat ON cat.categoria_id = c.categoria_id
WHERE a.stato <> 'Annullato'
  AND (:mese_da IS NULL OR a.data_assegnazione >= to_date(:mese_da, 'YYYY-MM'))
  AND (:mese_a  IS NULL OR a.data_assegnazione <  to_date(:mese_a, 'YYYY-MM') + INTERVAL '1 month')
  AND (:categoria_id  IS NULL OR c.categoria_id = :categoria_id)
  AND (:dipendente_id IS NULL OR a.dipendente_id = :dipendente_id)
GROUP BY mese, categoria
ORDER BY mese, categoria;
```

- `count(*)` non è mai 0 dentro un gruppo, quindi la divisione è sicura.
- `< primo giorno del mese dopo` include tutto il mese `:mese_a`, qualunque sia il numero di giorni.
- In C# lo stesso filtro è scritto `data_assegnazione <= ultimo giorno del mese` (`DateTime.DaysInMonth`): il risultato è uguale, ma con `a=9999-12` il "primo giorno del mese dopo" cadrebbe nell'anno 10000, che `DateOnly` non ammette (500).
- Nessun gruppo → lista vuota, 200.

### GET /api/statistiche/personali

Stessa query, con `:dipendente_id` = id dal token (il filtro `dipendenteId` non esiste).
