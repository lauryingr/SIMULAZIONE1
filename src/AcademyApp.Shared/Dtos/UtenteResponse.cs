namespace AcademyApp.Shared.Dtos;

// Dati pubblici di un utente: mai la password o il suo hash.
public class UtenteResponse
{
    public int UtenteId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cognome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
