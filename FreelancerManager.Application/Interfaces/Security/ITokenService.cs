using FreelancerManager.Domain.Entities;

namespace FreelancerManager.Application.Interfaces.Security;

public sealed record GeneratedToken(string Token, DateTime ExpiresAt);

/// <summary>Geração do token de acesso (JWT na implementação atual).</summary>
public interface ITokenService
{
    GeneratedToken GenerateToken(User user);
}
