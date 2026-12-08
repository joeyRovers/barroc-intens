using System.Threading.Tasks;
using baroc_intens.Data;
using baroc_intens.Models;
using Microsoft.EntityFrameworkCore;

namespace baroc_intens.Services;

public sealed class AuthService
{
    //authenticeert een gebruiker op basis van de opgegeven gebruikersnaam en wachtwoord, en retourneert de bijbehorende AppUser als de authenticatie succesvol is, anders null.
    public async Task<AppUser?> AuthenticateAsync(string username, string password)
    {
        var normalizedUsername = username.Trim().ToLowerInvariant();
        if (normalizedUsername.Length == 0 || password.Length == 0)
        {
            return null;
        }
        // haalt de gebruiker op uit de database op basis van de genormaliseerde gebruikersnaam
        await using var database = new BarrocDbContext();
        var user = await database.Users.FirstOrDefaultAsync(
            candidate => candidate.Username.ToLower() == normalizedUsername);
        // controleert of de opgegeven wachtwoord overeenkomt met het opgeslagen wachtwoord van de gebruiker
        return user is not null && PasswordHasher.Verify(password, user.PasswordSalt, user.PasswordHash)
            ? user
            : null;
    }
}
