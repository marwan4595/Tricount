using System.Security.Cryptography;
using System.Text;

namespace TricountApp.Helpers;

public static class PasswordHasher
{
    // Génère un hash sécurisé + un salt
    public static string Hash(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password cannot be empty");

        // 16 bytes de salt
        var saltBytes = RandomNumberGenerator.GetBytes(16);
        var salt = Convert.ToBase64String(saltBytes);

        var hash = ComputeHash(password, salt);

        // Format stocké en DB : "salt:hash"
        return $"{salt}:{hash}";
    }

    // Vérifie un password clair contre un hash "salt:hash"
    public static bool Verify(string stored, string password)
    {
        if (string.IsNullOrWhiteSpace(stored))
            return false;

        var parts = stored.Split(':');
        if (parts.Length != 2)
            return false;

        var salt = parts[0];
        var storedHash = parts[1];

        var computed = ComputeHash(password, salt);

        return storedHash == computed;
    }

    private static string ComputeHash(string password, string salt)
    {
        using var sha = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password + salt);
        var hashBytes = sha.ComputeHash(bytes);
        return Convert.ToBase64String(hashBytes);
    }
}
