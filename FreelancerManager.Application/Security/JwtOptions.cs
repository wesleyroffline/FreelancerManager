namespace FreelancerManager.Application.Security;

/// <summary>
/// Configuração do JWT. A <see cref="Key"/> nunca deve ser commitada:
/// em desenvolvimento vem de user-secrets e em produção de variável
/// de ambiente (Jwt__Key). Ver README, seção "Autenticação".
/// </summary>
public sealed class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "FreelancerManager.API";
    public string Audience { get; set; } = "FreelancerManager.Web";
    public double ExpirationHours { get; set; } = 2;
}
