using Microsoft.EntityFrameworkCore;
using AcademyApp.Api.Models;

namespace AcademyApp.Api.Data;

public class AcademyDbContext(DbContextOptions<AcademyDbContext> options) : DbContext(options)
{
    // Hash BCrypt di "Password123!", uguale per tutti gli utenti di test.
    // Deve essere un valore fisso: se si calcolasse qui con BCrypt.HashPassword,
    // ogni migration vedrebbe un hash diverso e rigenererebbe il seed.
    private const string PasswordTestHash = "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW";

    public DbSet<Categoria> Categorie => Set<Categoria>();
    public DbSet<Utente> Utenti => Set<Utente>();
    public DbSet<CorsoAcademy> Corsi => Set<CorsoAcademy>();
    public DbSet<AssegnazioneCorso> Assegnazioni => Set<AssegnazioneCorso>();

    // Aggiornamento delle scadute (query-endpoint.md, sezione 0): da chiamare prima di ogni
    // endpoint che legge o modifica assegnazioni. Un solo UPDATE, senza caricare le righe.
    public Task<int> AggiornaScaduteAsync()
    {
        var oggi = DateOnly.FromDateTime(DateTime.Today);
        return Assegnazioni
            .Where(a => a.Stato == "Assegnato" && a.DataScadenza < oggi)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Stato, "Scaduto"));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // citext = testo confrontato senza distinzione maiuscole/minuscole.
        // Serve per nome categoria ed email: "Sicurezza" e "sicurezza" sono lo stesso valore.
        modelBuilder.HasPostgresExtension("citext");

        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.ToTable("categorie");
            entity.HasKey(c => c.CategoriaId);
            // Il seed inserisce id espliciti: l'identity parte da 100 per non scontrarsi con quelli.
            entity.Property(c => c.CategoriaId).HasColumnName("categoria_id").HasIdentityOptions(startValue: 100);
            entity.Property(c => c.Nome).HasColumnName("nome").HasColumnType("citext").HasMaxLength(100).IsRequired();
            entity.HasIndex(c => c.Nome).IsUnique();
        });

        modelBuilder.Entity<Utente>(entity =>
        {
            entity.ToTable("utenti", t =>
                t.HasCheckConstraint("ck_utenti_ruolo", "ruolo IN ('Dipendente', 'Referente')"));
            entity.HasKey(u => u.UtenteId);
            entity.Property(u => u.UtenteId).HasColumnName("utente_id").HasIdentityOptions(startValue: 100);
            entity.Property(u => u.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
            entity.Property(u => u.Cognome).HasColumnName("cognome").HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasColumnName("email").HasColumnType("citext").HasMaxLength(255).IsRequired();
            entity.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(u => u.Ruolo).HasColumnName("ruolo").HasMaxLength(20).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<CorsoAcademy>(entity =>
        {
            entity.ToTable("corsi", t =>
                t.HasCheckConstraint("ck_corsi_durata_ore", "durata_ore > 0"));
            entity.HasKey(c => c.CorsoId);
            entity.Property(c => c.CorsoId).HasColumnName("corso_id").HasIdentityOptions(startValue: 100);
            entity.Property(c => c.Titolo).HasColumnName("titolo").HasMaxLength(200).IsRequired();
            entity.Property(c => c.Descrizione).HasColumnName("descrizione").IsRequired();
            entity.Property(c => c.CategoriaId).HasColumnName("categoria_id");
            entity.Property(c => c.DurataOre).HasColumnName("durata_ore");
            entity.Property(c => c.Obbligatorio).HasColumnName("obbligatorio").HasDefaultValue(false);
            // Niente HasDefaultValue(true): EF tratterebbe un false come "non impostato"
            // e il db metterebbe true. Il default true lo dà l'inizializzatore della classe.
            entity.Property(c => c.Attivo).HasColumnName("attivo");

            entity.HasOne(c => c.Categoria)
                .WithMany(cat => cat.Corsi)
                .HasForeignKey(c => c.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssegnazioneCorso>(entity =>
        {
            entity.ToTable("assegnazioni_corsi", t =>
            {
                t.HasCheckConstraint("ck_assegnazioni_stato",
                    "stato IN ('Assegnato', 'Completato', 'Scaduto', 'Annullato')");
                t.HasCheckConstraint("ck_assegnazioni_scadenza",
                    "data_scadenza >= data_assegnazione");
                t.HasCheckConstraint("ck_assegnazioni_completamento",
                    "data_completamento IS NULL OR data_completamento >= data_assegnazione");
                t.HasCheckConstraint("ck_assegnazioni_completato_con_data",
                    "stato <> 'Completato' OR data_completamento IS NOT NULL");
            });
            entity.HasKey(a => a.AssegnazioneId);
            entity.Property(a => a.AssegnazioneId).HasColumnName("assegnazione_id").HasIdentityOptions(startValue: 100);
            entity.Property(a => a.CorsoId).HasColumnName("corso_id");
            entity.Property(a => a.DipendenteId).HasColumnName("dipendente_id");
            entity.Property(a => a.DataAssegnazione).HasColumnName("data_assegnazione");
            entity.Property(a => a.DataScadenza).HasColumnName("data_scadenza");
            entity.Property(a => a.Stato).HasColumnName("stato").HasMaxLength(20).IsRequired();
            entity.Property(a => a.DataCompletamento).HasColumnName("data_completamento");
            entity.Property(a => a.MotivoAnnullamento).HasColumnName("motivo_annullamento").HasMaxLength(500);

            // Restrict: un corso con assegnazioni non si elimina (il 409 lo dà comunque il backend prima).
            entity.HasOne(a => a.Corso)
                .WithMany(c => c.Assegnazioni)
                .HasForeignKey(a => a.CorsoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Dipendente)
                .WithMany(u => u.Assegnazioni)
                .HasForeignKey(a => a.DipendenteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        SeedDati(modelBuilder);
    }

    // Dati di test "fotografati" al 7 dicembre 2026: gli stati sono coerenti con quella data.
    // Dopo, le assegnazioni "Assegnato" con scadenza passata diventano "Scaduto"
    // grazie all'aggiornamento che il backend esegue prima delle letture.
    private static void SeedDati(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categoria>().HasData(
            new Categoria { CategoriaId = 1, Nome = "Sicurezza" },
            new Categoria { CategoriaId = 2, Nome = "Privacy e GDPR" },
            new Categoria { CategoriaId = 3, Nome = "Informatica" },
            new Categoria { CategoriaId = 4, Nome = "Soft skills" },
            new Categoria { CategoriaId = 5, Nome = "Lingue" }
        );

        modelBuilder.Entity<Utente>().HasData(
            // Referenti Academy
            new Utente { UtenteId = 1, Nome = "Giulia", Cognome = "Ferri", Email = "giulia.ferri@azienda.it", PasswordHash = PasswordTestHash, Ruolo = "Referente" },
            new Utente { UtenteId = 2, Nome = "Paolo", Cognome = "Conti", Email = "paolo.conti@azienda.it", PasswordHash = PasswordTestHash, Ruolo = "Referente" },
            // Dipendenti
            new Utente { UtenteId = 3, Nome = "Luca", Cognome = "Moretti", Email = "luca.moretti@azienda.it", PasswordHash = PasswordTestHash, Ruolo = "Dipendente" },
            new Utente { UtenteId = 4, Nome = "Sara", Cognome = "Colombo", Email = "sara.colombo@azienda.it", PasswordHash = PasswordTestHash, Ruolo = "Dipendente" },
            new Utente { UtenteId = 5, Nome = "Andrea", Cognome = "Ricci", Email = "andrea.ricci@azienda.it", PasswordHash = PasswordTestHash, Ruolo = "Dipendente" },
            new Utente { UtenteId = 6, Nome = "Elena", Cognome = "Galli", Email = "elena.galli@azienda.it", PasswordHash = PasswordTestHash, Ruolo = "Dipendente" },
            // Nessuna assegnazione: per provare la lista vuota
            new Utente { UtenteId = 7, Nome = "Davide", Cognome = "Marino", Email = "davide.marino@azienda.it", PasswordHash = PasswordTestHash, Ruolo = "Dipendente" }
        );

        modelBuilder.Entity<CorsoAcademy>().HasData(
            new CorsoAcademy { CorsoId = 1, Titolo = "Sicurezza sul lavoro - formazione generale", Descrizione = "Concetti di rischio, danno, prevenzione e protezione. Organizzazione della sicurezza in azienda, diritti e doveri dei lavoratori.", CategoriaId = 1, DurataOre = 4, Obbligatorio = true, Attivo = true },
            new CorsoAcademy { CorsoId = 2, Titolo = "Antincendio - rischio basso", Descrizione = "Prevenzione incendi, uso degli estintori e procedure di evacuazione per le aziende a rischio basso.", CategoriaId = 1, DurataOre = 4, Obbligatorio = true, Attivo = true },
            new CorsoAcademy { CorsoId = 3, Titolo = "GDPR per tutti i dipendenti", Descrizione = "Principi del regolamento europeo sulla protezione dei dati, trattamento dei dati personali e gestione delle violazioni.", CategoriaId = 2, DurataOre = 3, Obbligatorio = true, Attivo = true },
            new CorsoAcademy { CorsoId = 4, Titolo = "Phishing e sicurezza informatica", Descrizione = "Come riconoscere email di phishing, gestire le password e segnalare un incidente informatico.", CategoriaId = 3, DurataOre = 2, Obbligatorio = false, Attivo = true },
            new CorsoAcademy { CorsoId = 5, Titolo = "Excel avanzato", Descrizione = "Tabelle pivot, funzioni di ricerca, formattazione condizionale e grafici per l'analisi dei dati.", CategoriaId = 3, DurataOre = 8, Obbligatorio = false, Attivo = true },
            new CorsoAcademy { CorsoId = 6, Titolo = "Comunicazione efficace", Descrizione = "Ascolto attivo, gestione dei conflitti e comunicazione con colleghi e clienti.", CategoriaId = 4, DurataOre = 6, Obbligatorio = false, Attivo = true },
            // Non attivo CON assegnazioni: non eliminabile, non assegnabile, assegnazione aperta non completabile
            new CorsoAcademy { CorsoId = 7, Titolo = "Gestione del tempo", Descrizione = "Pianificazione delle attività, priorità e strumenti per organizzare la giornata lavorativa.", CategoriaId = 4, DurataOre = 4, Obbligatorio = false, Attivo = false },
            // Attivo SENZA assegnazioni: eliminabile
            new CorsoAcademy { CorsoId = 8, Titolo = "Primo soccorso aziendale", Descrizione = "Riconoscere un'emergenza sanitaria, allertare i soccorsi e prestare il primo intervento.", CategoriaId = 1, DurataOre = 12, Obbligatorio = true, Attivo = true },
            // Non attivo SENZA assegnazioni: per provare la riattivazione
            new CorsoAcademy { CorsoId = 9, Titolo = "Inglese business B1", Descrizione = "Email, riunioni e telefonate in inglese in contesto lavorativo.", CategoriaId = 5, DurataOre = 20, Obbligatorio = false, Attivo = false }
        );

        modelBuilder.Entity<AssegnazioneCorso>().HasData(
            // Settembre 2026
            new AssegnazioneCorso { AssegnazioneId = 1, CorsoId = 1, DipendenteId = 3, DataAssegnazione = new DateOnly(2026, 9, 1), DataScadenza = new DateOnly(2026, 9, 30), Stato = "Completato", DataCompletamento = new DateOnly(2026, 9, 15) },
            new AssegnazioneCorso { AssegnazioneId = 2, CorsoId = 1, DipendenteId = 4, DataAssegnazione = new DateOnly(2026, 9, 1), DataScadenza = new DateOnly(2026, 9, 30), Stato = "Completato", DataCompletamento = new DateOnly(2026, 9, 20) },
            new AssegnazioneCorso { AssegnazioneId = 3, CorsoId = 1, DipendenteId = 5, DataAssegnazione = new DateOnly(2026, 9, 1), DataScadenza = new DateOnly(2026, 9, 30), Stato = "Scaduto" },
            new AssegnazioneCorso { AssegnazioneId = 4, CorsoId = 3, DipendenteId = 3, DataAssegnazione = new DateOnly(2026, 9, 10), DataScadenza = new DateOnly(2026, 10, 10), Stato = "Completato", DataCompletamento = new DateOnly(2026, 10, 2) },
            new AssegnazioneCorso { AssegnazioneId = 5, CorsoId = 3, DipendenteId = 6, DataAssegnazione = new DateOnly(2026, 9, 10), DataScadenza = new DateOnly(2026, 10, 10), Stato = "Annullato", MotivoAnnullamento = "Dipendente in congedo" },
            // Ottobre 2026
            new AssegnazioneCorso { AssegnazioneId = 6, CorsoId = 2, DipendenteId = 3, DataAssegnazione = new DateOnly(2026, 10, 5), DataScadenza = new DateOnly(2026, 11, 5), Stato = "Completato", DataCompletamento = new DateOnly(2026, 10, 20) },
            new AssegnazioneCorso { AssegnazioneId = 7, CorsoId = 2, DipendenteId = 4, DataAssegnazione = new DateOnly(2026, 10, 5), DataScadenza = new DateOnly(2026, 11, 5), Stato = "Scaduto" },
            new AssegnazioneCorso { AssegnazioneId = 8, CorsoId = 5, DipendenteId = 5, DataAssegnazione = new DateOnly(2026, 10, 12), DataScadenza = new DateOnly(2026, 12, 31), Stato = "Assegnato" },
            new AssegnazioneCorso { AssegnazioneId = 9, CorsoId = 6, DipendenteId = 6, DataAssegnazione = new DateOnly(2026, 10, 15), DataScadenza = new DateOnly(2026, 11, 30), Stato = "Completato", DataCompletamento = new DateOnly(2026, 11, 28) },
            // Corso 7 non attivo: assegnazione aperta ma non completabile
            new AssegnazioneCorso { AssegnazioneId = 10, CorsoId = 7, DipendenteId = 4, DataAssegnazione = new DateOnly(2026, 10, 20), DataScadenza = new DateOnly(2026, 12, 20), Stato = "Assegnato" },
            // Novembre 2026
            new AssegnazioneCorso { AssegnazioneId = 11, CorsoId = 4, DipendenteId = 3, DataAssegnazione = new DateOnly(2026, 11, 3), DataScadenza = new DateOnly(2026, 12, 15), Stato = "Assegnato" },
            new AssegnazioneCorso { AssegnazioneId = 12, CorsoId = 4, DipendenteId = 4, DataAssegnazione = new DateOnly(2026, 11, 3), DataScadenza = new DateOnly(2026, 12, 15), Stato = "Completato", DataCompletamento = new DateOnly(2026, 11, 10) },
            new AssegnazioneCorso { AssegnazioneId = 13, CorsoId = 4, DipendenteId = 5, DataAssegnazione = new DateOnly(2026, 11, 3), DataScadenza = new DateOnly(2026, 11, 30), Stato = "Scaduto" },
            new AssegnazioneCorso { AssegnazioneId = 14, CorsoId = 4, DipendenteId = 6, DataAssegnazione = new DateOnly(2026, 11, 3), DataScadenza = new DateOnly(2027, 1, 15), Stato = "Assegnato" },
            new AssegnazioneCorso { AssegnazioneId = 15, CorsoId = 3, DipendenteId = 5, DataAssegnazione = new DateOnly(2026, 11, 10), DataScadenza = new DateOnly(2026, 12, 10), Stato = "Assegnato" },
            // Annullata senza motivo (il motivo è facoltativo)
            new AssegnazioneCorso { AssegnazioneId = 16, CorsoId = 6, DipendenteId = 3, DataAssegnazione = new DateOnly(2026, 11, 18), DataScadenza = new DateOnly(2027, 1, 31), Stato = "Annullato" },
            // Dicembre 2026
            new AssegnazioneCorso { AssegnazioneId = 17, CorsoId = 1, DipendenteId = 6, DataAssegnazione = new DateOnly(2026, 12, 1), DataScadenza = new DateOnly(2027, 1, 31), Stato = "Assegnato" },
            // Andrea ha già il corso 1 "Scaduto" (id 3): una nuova assegnazione dello stesso corso è ammessa
            new AssegnazioneCorso { AssegnazioneId = 18, CorsoId = 1, DipendenteId = 5, DataAssegnazione = new DateOnly(2026, 12, 1), DataScadenza = new DateOnly(2027, 1, 31), Stato = "Assegnato" },
            new AssegnazioneCorso { AssegnazioneId = 19, CorsoId = 5, DipendenteId = 3, DataAssegnazione = new DateOnly(2026, 12, 2), DataScadenza = new DateOnly(2027, 2, 28), Stato = "Completato", DataCompletamento = new DateOnly(2026, 12, 5) },
            new AssegnazioneCorso { AssegnazioneId = 20, CorsoId = 2, DipendenteId = 6, DataAssegnazione = new DateOnly(2026, 12, 3), DataScadenza = new DateOnly(2027, 1, 10), Stato = "Assegnato" }
        );
    }
}
