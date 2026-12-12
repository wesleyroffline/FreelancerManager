using System.Security.Cryptography;
using FreelancerManager.Application.Interfaces.Security;

namespace FreelancerManager.Infrastructure.Security;

/// <summary>
/// Hash de senha PBKDF2-HMAC-SHA256 com salt aleatório por senha,
/// usando apenas a BCL (sem dependência externa).
/// Formato gravado: pbkdf2-sha256$&lt;iterações&gt;$&lt;salt base64&gt;$&lt;hash base64&gt;
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 600_000; // recomendação OWASP p/ PBKDF2-HMAC-SHA256
    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;
    private const string AlgorithmMarker = "pbkdf2-sha256";

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, HashSizeBytes);

        return $"{AlgorithmMarker}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(passwordHash))
            return false;

        var parts = passwordHash.Split('$');
        if (parts.Length != 4 || parts[0] != AlgorithmMarker
            || !int.TryParse(parts[1], out var iterations) || iterations <= 0)
            return false;

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedHash = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length == 0 || expectedHash.Length == 0)
            return false;

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
