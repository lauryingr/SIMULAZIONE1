using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AcademyApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class Iniziale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "categorie",
                columns: table => new
                {
                    categoria_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'100', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "citext", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categorie", x => x.categoria_id);
                });

            migrationBuilder.CreateTable(
                name: "utenti",
                columns: table => new
                {
                    utente_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'100', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    cognome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    ruolo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utenti", x => x.utente_id);
                    table.CheckConstraint("ck_utenti_ruolo", "ruolo IN ('Dipendente', 'Referente')");
                });

            migrationBuilder.CreateTable(
                name: "corsi",
                columns: table => new
                {
                    corso_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'100', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    titolo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descrizione = table.Column<string>(type: "text", nullable: false),
                    categoria_id = table.Column<int>(type: "integer", nullable: false),
                    durata_ore = table.Column<int>(type: "integer", nullable: false),
                    obbligatorio = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    attivo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_corsi", x => x.corso_id);
                    table.CheckConstraint("ck_corsi_durata_ore", "durata_ore > 0");
                    table.ForeignKey(
                        name: "FK_corsi_categorie_categoria_id",
                        column: x => x.categoria_id,
                        principalTable: "categorie",
                        principalColumn: "categoria_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assegnazioni_corsi",
                columns: table => new
                {
                    assegnazione_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'100', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    corso_id = table.Column<int>(type: "integer", nullable: false),
                    dipendente_id = table.Column<int>(type: "integer", nullable: false),
                    data_assegnazione = table.Column<DateOnly>(type: "date", nullable: false),
                    data_scadenza = table.Column<DateOnly>(type: "date", nullable: false),
                    stato = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    data_completamento = table.Column<DateOnly>(type: "date", nullable: true),
                    motivo_annullamento = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assegnazioni_corsi", x => x.assegnazione_id);
                    table.CheckConstraint("ck_assegnazioni_completamento", "data_completamento IS NULL OR data_completamento >= data_assegnazione");
                    table.CheckConstraint("ck_assegnazioni_completato_con_data", "stato <> 'Completato' OR data_completamento IS NOT NULL");
                    table.CheckConstraint("ck_assegnazioni_scadenza", "data_scadenza >= data_assegnazione");
                    table.CheckConstraint("ck_assegnazioni_stato", "stato IN ('Assegnato', 'Completato', 'Scaduto', 'Annullato')");
                    table.ForeignKey(
                        name: "FK_assegnazioni_corsi_corsi_corso_id",
                        column: x => x.corso_id,
                        principalTable: "corsi",
                        principalColumn: "corso_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assegnazioni_corsi_utenti_dipendente_id",
                        column: x => x.dipendente_id,
                        principalTable: "utenti",
                        principalColumn: "utente_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "categorie",
                columns: new[] { "categoria_id", "nome" },
                values: new object[,]
                {
                    { 1, "Sicurezza" },
                    { 2, "Privacy e GDPR" },
                    { 3, "Informatica" },
                    { 4, "Soft skills" },
                    { 5, "Lingue" }
                });

            migrationBuilder.InsertData(
                table: "utenti",
                columns: new[] { "utente_id", "cognome", "email", "nome", "password_hash", "ruolo" },
                values: new object[,]
                {
                    { 1, "Ferri", "giulia.ferri@azienda.it", "Giulia", "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW", "Referente" },
                    { 2, "Conti", "paolo.conti@azienda.it", "Paolo", "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW", "Referente" },
                    { 3, "Moretti", "luca.moretti@azienda.it", "Luca", "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW", "Dipendente" },
                    { 4, "Colombo", "sara.colombo@azienda.it", "Sara", "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW", "Dipendente" },
                    { 5, "Ricci", "andrea.ricci@azienda.it", "Andrea", "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW", "Dipendente" },
                    { 6, "Galli", "elena.galli@azienda.it", "Elena", "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW", "Dipendente" },
                    { 7, "Marino", "davide.marino@azienda.it", "Davide", "$2a$11$JJ71H0as.8Qh09KRo/H/1OMXeMUKF3c8cuJEJA11IswgrSjTyfOaW", "Dipendente" }
                });

            migrationBuilder.InsertData(
                table: "corsi",
                columns: new[] { "corso_id", "attivo", "categoria_id", "descrizione", "durata_ore", "obbligatorio", "titolo" },
                values: new object[,]
                {
                    { 1, true, 1, "Concetti di rischio, danno, prevenzione e protezione. Organizzazione della sicurezza in azienda, diritti e doveri dei lavoratori.", 4, true, "Sicurezza sul lavoro - formazione generale" },
                    { 2, true, 1, "Prevenzione incendi, uso degli estintori e procedure di evacuazione per le aziende a rischio basso.", 4, true, "Antincendio - rischio basso" },
                    { 3, true, 2, "Principi del regolamento europeo sulla protezione dei dati, trattamento dei dati personali e gestione delle violazioni.", 3, true, "GDPR per tutti i dipendenti" }
                });

            migrationBuilder.InsertData(
                table: "corsi",
                columns: new[] { "corso_id", "attivo", "categoria_id", "descrizione", "durata_ore", "titolo" },
                values: new object[,]
                {
                    { 4, true, 3, "Come riconoscere email di phishing, gestire le password e segnalare un incidente informatico.", 2, "Phishing e sicurezza informatica" },
                    { 5, true, 3, "Tabelle pivot, funzioni di ricerca, formattazione condizionale e grafici per l'analisi dei dati.", 8, "Excel avanzato" },
                    { 6, true, 4, "Ascolto attivo, gestione dei conflitti e comunicazione con colleghi e clienti.", 6, "Comunicazione efficace" },
                    { 7, false, 4, "Pianificazione delle attività, priorità e strumenti per organizzare la giornata lavorativa.", 4, "Gestione del tempo" }
                });

            migrationBuilder.InsertData(
                table: "corsi",
                columns: new[] { "corso_id", "attivo", "categoria_id", "descrizione", "durata_ore", "obbligatorio", "titolo" },
                values: new object[] { 8, true, 1, "Riconoscere un'emergenza sanitaria, allertare i soccorsi e prestare il primo intervento.", 12, true, "Primo soccorso aziendale" });

            migrationBuilder.InsertData(
                table: "corsi",
                columns: new[] { "corso_id", "attivo", "categoria_id", "descrizione", "durata_ore", "titolo" },
                values: new object[] { 9, false, 5, "Email, riunioni e telefonate in inglese in contesto lavorativo.", 20, "Inglese business B1" });

            migrationBuilder.InsertData(
                table: "assegnazioni_corsi",
                columns: new[] { "assegnazione_id", "corso_id", "data_assegnazione", "data_completamento", "data_scadenza", "dipendente_id", "motivo_annullamento", "stato" },
                values: new object[,]
                {
                    { 1, 1, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 15), new DateOnly(2026, 9, 30), 3, null, "Completato" },
                    { 2, 1, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 20), new DateOnly(2026, 9, 30), 4, null, "Completato" },
                    { 3, 1, new DateOnly(2026, 9, 1), null, new DateOnly(2026, 9, 30), 5, null, "Scaduto" },
                    { 4, 3, new DateOnly(2026, 9, 10), new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 10), 3, null, "Completato" },
                    { 5, 3, new DateOnly(2026, 9, 10), null, new DateOnly(2026, 10, 10), 6, "Dipendente in congedo", "Annullato" },
                    { 6, 2, new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 20), new DateOnly(2026, 11, 5), 3, null, "Completato" },
                    { 7, 2, new DateOnly(2026, 10, 5), null, new DateOnly(2026, 11, 5), 4, null, "Scaduto" },
                    { 8, 5, new DateOnly(2026, 10, 12), null, new DateOnly(2026, 12, 31), 5, null, "Assegnato" },
                    { 9, 6, new DateOnly(2026, 10, 15), new DateOnly(2026, 11, 28), new DateOnly(2026, 11, 30), 6, null, "Completato" },
                    { 10, 7, new DateOnly(2026, 10, 20), null, new DateOnly(2026, 12, 20), 4, null, "Assegnato" },
                    { 11, 4, new DateOnly(2026, 11, 3), null, new DateOnly(2026, 12, 15), 3, null, "Assegnato" },
                    { 12, 4, new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 10), new DateOnly(2026, 12, 15), 4, null, "Completato" },
                    { 13, 4, new DateOnly(2026, 11, 3), null, new DateOnly(2026, 11, 30), 5, null, "Scaduto" },
                    { 14, 4, new DateOnly(2026, 11, 3), null, new DateOnly(2027, 1, 15), 6, null, "Assegnato" },
                    { 15, 3, new DateOnly(2026, 11, 10), null, new DateOnly(2026, 12, 10), 5, null, "Assegnato" },
                    { 16, 6, new DateOnly(2026, 11, 18), null, new DateOnly(2027, 1, 31), 3, null, "Annullato" },
                    { 17, 1, new DateOnly(2026, 12, 1), null, new DateOnly(2027, 1, 31), 6, null, "Assegnato" },
                    { 18, 1, new DateOnly(2026, 12, 1), null, new DateOnly(2027, 1, 31), 5, null, "Assegnato" },
                    { 19, 5, new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 5), new DateOnly(2027, 2, 28), 3, null, "Completato" },
                    { 20, 2, new DateOnly(2026, 12, 3), null, new DateOnly(2027, 1, 10), 6, null, "Assegnato" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_assegnazioni_corsi_corso_id",
                table: "assegnazioni_corsi",
                column: "corso_id");

            migrationBuilder.CreateIndex(
                name: "IX_assegnazioni_corsi_dipendente_id",
                table: "assegnazioni_corsi",
                column: "dipendente_id");

            migrationBuilder.CreateIndex(
                name: "IX_categorie_nome",
                table: "categorie",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_corsi_categoria_id",
                table: "corsi",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "IX_utenti_email",
                table: "utenti",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assegnazioni_corsi");

            migrationBuilder.DropTable(
                name: "corsi");

            migrationBuilder.DropTable(
                name: "utenti");

            migrationBuilder.DropTable(
                name: "categorie");
        }
    }
}
