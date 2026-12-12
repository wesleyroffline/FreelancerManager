using System.Net.Mail;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Domain.Entities;

/// <summary>
/// Usuário (freelancer) dono dos clientes, contratos e recibos.
/// A senha nunca é guardada em texto puro: apenas o hash PBKDF2
/// gerado na camada de Infrastructure.
/// </summary>
public sealed class User
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private User() { }

    public User(string name, string email, string passwordHash)
    {
        ValidateName(name);
        var normalizedEmail = ValidateEmail(email);
        ValidatePasswordHash(passwordHash);

        Id = Guid.NewGuid();
        Name = name.Trim();
        Email = normalizedEmail;
        PasswordHash = passwordHash;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>Normaliza o e-mail para busca/comparação (trim + minúsculas).</summary>
    public static string NormalizeEmail(string? email)
        => (email ?? string.Empty).Trim().ToLowerInvariant();

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do usuário é obrigatório.");
    }

    private static string ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("O e-mail informado é inválido.");

        var trimmed = email.Trim();
        try
        {
            var address = new MailAddress(trimmed);
            if (!string.Equals(address.Address, trimmed, StringComparison.OrdinalIgnoreCase))
                throw new DomainException("O e-mail informado é inválido.");
        }
        catch (FormatException)
        {
            throw new DomainException("O e-mail informado é inválido.");
        }

        return NormalizeEmail(trimmed);
    }

    private static void ValidatePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("O hash da senha é obrigatório.");
    }
}
