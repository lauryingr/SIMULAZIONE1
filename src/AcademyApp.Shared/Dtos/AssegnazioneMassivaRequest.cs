using System.ComponentModel.DataAnnotations;

namespace AcademyApp.Shared.Dtos;

// Body di POST /api/assegnazioni-corsi/massiva: un corso a più dipendenti.
public class AssegnazioneMassivaRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Il corso è obbligatorio.")]
    public int CorsoId { get; set; }

    [Required(ErrorMessage = "Seleziona almeno un dipendente.")]
    [MinLength(1, ErrorMessage = "Seleziona almeno un dipendente.")]
    public List<int> DipendentiIds { get; set; } = [];

    [Required(ErrorMessage = "La data di scadenza è obbligatoria.")]
    public DateOnly? DataScadenza { get; set; }
}
