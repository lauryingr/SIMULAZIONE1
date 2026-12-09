using System.ComponentModel.DataAnnotations;

namespace AcademyApp.Shared.Dtos;

// Body facoltativo di PUT /api/assegnazioni-corsi/{id}/annulla.
public class AnnullaAssegnazioneRequest
{
    [MaxLength(500, ErrorMessage = "Il motivo può avere al massimo 500 caratteri.")]
    public string? MotivoAnnullamento { get; set; }
}
