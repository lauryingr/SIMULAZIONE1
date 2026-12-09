namespace AcademyApp.Shared.Dtos;

// Una riga delle statistiche: un mese (della data di assegnazione) e una categoria.
public class StatisticaResponse
{
    public string Mese { get; set; } = string.Empty;   // AAAA-MM
    public string Categoria { get; set; } = string.Empty;
    public int NumeroAssegnazioni { get; set; }
    public int NumeroCompletamenti { get; set; }
    public int NumeroScaduti { get; set; }
    public int NumeroInCorso { get; set; }
    public decimal PercentualeCompletamento { get; set; }
}
