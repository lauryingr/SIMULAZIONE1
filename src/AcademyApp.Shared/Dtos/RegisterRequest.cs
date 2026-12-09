using System.ComponentModel.DataAnnotations;

namespace AcademyApp.Shared.Dtos;

// Body di POST /api/utenti/register (solo referente). Il ruolo non c'è:
// l'API crea sempre un "Dipendente", qualunque cosa arrivi nel body.
// Le lunghezze massime sono quelle delle colonne del db (vedi documenti/database.md).
public class RegisterRequest
{
    [Required(ErrorMessage = "Il nome è obbligatorio.")]
    [MaxLength(100, ErrorMessage = "Il nome può avere al massimo 100 caratteri.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Il cognome è obbligatorio.")]
    [MaxLength(100, ErrorMessage = "Il cognome può avere al massimo 100 caratteri.")]
    public string Cognome { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email è obbligatoria.")]
    [EmailAddress(ErrorMessage = "L'email non è in un formato valido.")]
    [MaxLength(255, ErrorMessage = "L'email può avere al massimo 255 caratteri.")]
    public string Email { get; set; } = string.Empty;

    // Nessuna lunghezza minima (scelta di progetto), massimo 100 caratteri in chiaro.
    [Required(ErrorMessage = "La password è obbligatoria.")]
    [MaxLength(100, ErrorMessage = "La password può avere al massimo 100 caratteri.")]
    public string Password { get; set; } = string.Empty;
}
