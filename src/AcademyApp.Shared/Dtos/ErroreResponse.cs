namespace AcademyApp.Shared.Dtos;

// Formato di tutti gli errori dell'API: { "errore": "..." }.
public class ErroreResponse
{
    public string Errore { get; set; } = string.Empty;
}
