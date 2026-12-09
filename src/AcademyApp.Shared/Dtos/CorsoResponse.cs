namespace AcademyApp.Shared.Dtos;

public class CorsoResponse
{
    public int CorsoId { get; set; }
    public string Titolo { get; set; } = string.Empty;
    public string Descrizione { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public int DurataOre { get; set; }
    public bool Obbligatorio { get; set; }
    public bool Attivo { get; set; }

    // Quante assegnazioni ha (in qualunque stato): se > 0 il corso non si può eliminare.
    public int NumeroAssegnazioni { get; set; }
}
