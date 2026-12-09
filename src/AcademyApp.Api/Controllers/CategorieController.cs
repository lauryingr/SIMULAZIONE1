using AcademyApp.Api.Data;
using AcademyApp.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademyApp.Api.Controllers;

[ApiController]
[Route("api/categorie")]
public class CategorieController(AcademyDbContext db) : ControllerBase
{
    // GET /api/categorie: qualunque utente collegato (basta il token, regola di Program.cs).
    // Serve ai menu a tendina: form corso e filtri.
    [HttpGet]
    public async Task<IActionResult> GetCategorie()
    {
        var categorie = await db.Categorie
            .OrderBy(c => c.Nome)
            .Select(c => new CategoriaResponse { CategoriaId = c.CategoriaId, Nome = c.Nome })
            .ToListAsync();

        return Ok(categorie);
    }
}
