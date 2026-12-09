namespace AcademyApp.Api.Models;

public class CorsoAcademy
{
    public int CorsoId { get; set; }
    public string Titolo { get; set; } = string.Empty;
    public string Descrizione { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public int DurataOre { get; set; }
    public bool Obbligatorio { get; set; }
    public bool Attivo { get; set; } = true;

    public Categoria Categoria { get; set; } = null!;
    public ICollection<AssegnazioneCorso> Assegnazioni { get; set; } = [];
}
