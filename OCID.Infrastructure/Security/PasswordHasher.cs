using System.Security.Cryptography;

namespace OCID.Infrastructure.Security;

/// <summary>
/// Hachage de mots de passe et de secrets client avec PBKDF2-SHA256 (System.Security.Cryptography, aucune bibliothèque externe).
/// </summary>
/// <remarks>
/// Format stocké : <c>pbkdf2$sha256$iterations$salt$hash</c> (sel et hash en Base64).
/// Les paramètres sont dans la valeur : on peut augmenter <see cref="Iterations"/> plus tard
/// sans invalider les anciens hash.
/// </remarks>
public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 600_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

        return $"pbkdf2$sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 5 || parts[0] != "pbkdf2" || parts[1] != "sha256"
            || !int.TryParse(parts[2], out var iterations))
            return false;

        var salt = Convert.FromBase64String(parts[3]);
        var expected = Convert.FromBase64String(parts[4]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}