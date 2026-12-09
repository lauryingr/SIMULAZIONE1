namespace AcademyApp.Shared.Dtos;

// Un'assegnazione con i dati del corso e del dipendente.
public class AssegnazioneResponse
{
    public int AssegnazioneId { get; set; }
    public DateOnly DataAssegnazione { get; set; }
    public DateOnly DataScadenza { get; set; }
    public string Stato { get; set; } = string.Empty;
    public DateOnly? DataCompletamento { get; set; }
    public string? MotivoAnnullamento { get; set; }

    public int CorsoId { get; set; }
    public string Titolo { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public int DurataOre { get; set; }
    public bool Obbligatorio { get; set; }
    // Un corso non attivo non si completa: serve alla UI per spegnere "Completa".
    public bool CorsoAttivo { get; set; }
    // Descrizione del corso: la vede il dipendente nella sua pagina.
    public string? Descrizione { get; set; }

    public int DipendenteId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cognome { get; set; } = string.Empty;
}
