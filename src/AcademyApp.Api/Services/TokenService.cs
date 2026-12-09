using System.Security.Claims;
using System.Text;
using AcademyApp.Api.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AcademyApp.Api.Services;

// Genera il token JWT della login. Chiave e scadenza arrivano da appsettings (sezione "Jwt"),
// le stesse che Program.cs usa per validare il token.
public class TokenService(IConfiguration configuration)
{
    public string GeneraToken(Utente utente)
    {
        var chiave = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Manca Jwt:Key nella configurazione.");
        var minuti = configuration.GetValue<int>("Jwt:ScadenzaMinuti");

        var descrittore = new SecurityTokenDescriptor
        {
            // Le due claim che leggono [Authorize(Roles)] e i controller.
            Subject = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, utente.UtenteId.ToString()),
                new Claim(ClaimTypes.Role, utente.Ruolo)
            ]),
            Expires = DateTime.UtcNow.AddMinutes(minuti),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chiave)),
                SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descrittore);
    }
}
