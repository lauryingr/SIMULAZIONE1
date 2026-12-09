using System.ComponentModel.DataAnnotations;

namespace AcademyApp.Shared.Dtos;

// Body di POST /api/corsi e PUT /api/corsi/{id}. "Attivo" non c'è:
// un corso nuovo è sempre attivo, e lo stato cambia solo con /disattiva e /riattiva.
public class CorsoRequest
{
    [Required(ErrorMessage = "Il titolo è obbligatorio.")]
    [MaxLength(200, ErrorMessage = "Il titolo può avere al massimo 200 caratteri.")]
    public string Titolo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descrizione è obbligatoria.")]
    public string Descrizione { get; set; } = string.Empty;

    // 0 = non scelta (anche quando manca nel JSON).
    [Range(1, int.MaxValue, ErrorMessage = "La categoria è obbligatoria.")]
    public int CategoriaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La durata deve essere di almeno 1 ora.")]
    public int DurataOre { get; set; }

    public bool Obbligatorio { get; set; }
}
