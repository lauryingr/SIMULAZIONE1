namespace AcademyApp.Api.Models;

public class Categoria
{
    public int CategoriaId { get; set; }
    public string Nome { get; set; } = string.Empty;

    public ICollection<CorsoAcademy> Corsi { get; set; } = [];
}
