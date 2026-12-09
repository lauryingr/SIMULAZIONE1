namespace AcademyApp.Api.Models;

public class AssegnazioneCorso
{
    public int AssegnazioneId { get; set; }
    public int CorsoId { get; set; }
    public int DipendenteId { get; set; }
    public DateOnly DataAssegnazione { get; set; }
    public DateOnly DataScadenza { get; set; }
    public string Stato { get; set; } = "Assegnato";
    public DateOnly? DataCompletamento { get; set; }
    public string? MotivoAnnullamento { get; set; }

    public CorsoAcademy Corso { get; set; } = null!;
    public Utente Dipendente { get; set; } = null!;
}
