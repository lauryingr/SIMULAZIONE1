namespace AcademyApp.Shared.Dtos;

// Risposta della login: il token più i dati che servono subito al Client
// (menu in base al ruolo, nome nella dashboard) senza decodificare il token.
public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public int UtenteId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cognome { get; set; } = string.Empty;
    public string Ruolo { get; set; } = string.Empty;
}
