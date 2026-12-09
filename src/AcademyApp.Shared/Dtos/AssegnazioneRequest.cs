using System.ComponentModel.DataAnnotations;

namespace AcademyApp.Shared.Dtos;

// Body di POST /api/assegnazioni-corsi e PUT /api/assegnazioni-corsi/{id}.
// Stato e dataAssegnazione non ci sono: li decide il backend.
public class AssegnazioneRequest
{
    // 0 = non scelto (anche quando manca nel JSON).
    [Range(1, int.MaxValue, ErrorMessage = "Il corso è obbligatorio.")]
    public int CorsoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Il dipendente è obbligatorio.")]
    public int DipendenteId { get; set; }

    // Nullable: così "manca" si distingue e dà il messaggio di [Required].
    [Required(ErrorMessage = "La data di scadenza è obbligatoria.")]
    public DateOnly? DataScadenza { get; set; }
}
