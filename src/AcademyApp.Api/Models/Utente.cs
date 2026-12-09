namespace AcademyApp.Api.Models;

public class Utente
{
    public int UtenteId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cognome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Ruolo { get; set; } = "Dipendente";

    public ICollection<AssegnazioneCorso> Assegnazioni { get; set; } = [];
}
