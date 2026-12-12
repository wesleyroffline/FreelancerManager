namespace FreelancerManager.Application.Interfaces.Security;

/// <summary>Hash de senha com salt (PBKDF2 na implementação atual).</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
