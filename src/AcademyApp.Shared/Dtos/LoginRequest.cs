using System.ComponentModel.DataAnnotations;

namespace AcademyApp.Shared.Dtos;

// Body di POST /api/utenti/login. Le stesse annotazioni le userà il form del Client.
public class LoginRequest
{
    [Required(ErrorMessage = "L'email è obbligatoria.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La password è obbligatoria.")]
    public string Password { get; set; } = string.Empty;
}
