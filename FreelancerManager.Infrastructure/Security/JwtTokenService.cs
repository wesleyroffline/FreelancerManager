using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FreelancerManager.Application.Interfaces.Security;
using FreelancerManager.Application.Security;
using FreelancerManager.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace FreelancerManager.Infrastructure.Security;

/// <summary>
/// Gera o JWT de acesso assinado com HMAC-SHA256. A chave vem da
/// configuração (user-secrets/variável de ambiente), nunca do código.
/// </summary>
public sealed class JwtTokenService(JwtOptions options) : ITokenService
{
    public GeneratedToken GenerateToken(User user)
    {
        if (string.IsNullOrWhiteSpace(options.Key) || options.Key.Length < 32)
            throw new InvalidOperationException(
                "A chave JWT (Jwt:Key) está ausente ou tem menos de 32 caracteres. " +
                "Configure-a com user-secrets ou variável de ambiente Jwt__Key.");

        var expiresAt = DateTime.UtcNow.AddHours(options.ExpirationHours);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Name, user.Name),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return new GeneratedToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
